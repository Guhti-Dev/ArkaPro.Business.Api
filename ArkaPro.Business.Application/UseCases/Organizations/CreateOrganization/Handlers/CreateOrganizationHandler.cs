using FluentValidation;
using Microsoft.Extensions.Logging;
using ArkaPro.Business.Application.Caching;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Application.Onboarding;
using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Contracts;
using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Interfaces;
using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Mappers;
using ArkaPro.Business.Domain.Entity.Staff;
using ArkaPro.Business.Domain.Exceptions;
using ArkaPro.Business.Domain.Interfaces;

namespace ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Handlers;

/// <summary>
/// Organização nova: empresa, unidade principal e o usuário como dono. Idempotente pelo id (que o
/// App.Api deriva da Idempotency-Key): a mesma chamada de novo devolve a que já existe. O usuário
/// (pessoa) vive no Customer; aqui só o código dele no colaborador.
/// </summary>
public class CreateOrganizationHandler : ICreateOrganizationHandler
{
    private readonly IValidator<CreateOrganizationCommand> _validator;
    private readonly IBusinessRepository _businesses;
    private readonly IUnitOfWork _unitOfWork;
    private readonly OnboardingService _onboarding;
    private readonly ICacheInvalidator _cache;
    private readonly ILogger<CreateOrganizationHandler> _logger;

    public CreateOrganizationHandler(
        IValidator<CreateOrganizationCommand> validator,
        IBusinessRepository businesses,
        IUnitOfWork unitOfWork,
        OnboardingService onboarding,
        ICacheInvalidator cache,
        ILogger<CreateOrganizationHandler> logger)
    {
        _validator  = validator;
        _businesses = businesses;
        _unitOfWork = unitOfWork;
        _onboarding = onboarding;
        _cache      = cache;
        _logger     = logger;
    }

    public async Task<CreateOrganizationResult> HandleAsync(CreateOrganizationCommand command, CancellationToken cancellationToken = default)
    {
        if (await ExistingAsync(command, cancellationToken) is { } existing) return existing;

        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid) throw new ValidationException(validation.Errors);

        // Um colaborador por usuário: quem já trabalha em outra organização ganha mais um vínculo
        var staff = await _businesses.GetStaffByUserAsync(command.OwnerUserId, cancellationToken);
        var isNewStaff = staff is null;
        staff ??= Staff.Create(command.OwnerUserId);
        // A primeira organização do usuário é a principal dele (a sessão cai nela)
        var business = CreateOrganizationMapper.ToBusiness(command, staff, isPrimary: staff.OperationalUnits.Count == 0);

        await _businesses.AddAsync(business, cancellationToken);
        if (isNewStaff) await _businesses.AddStaffAsync(staff, cancellationToken);
        try
        {
            await _unitOfWork.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // Duas chamadas com a mesma chave ao mesmo tempo: vale a que gravou primeiro
            if (await ExistingAsync(command, CancellationToken.None) is not { } created) throw;
            _logger.LogInformation(ex, "Organização {Organization} já criada por outra chamada.", command.OrganizationId);
            return created;
        }

        // Onboarding ligado ou não: o painel de gestão decide (recurso "app.onboarding")
        await _onboarding.InitializeAsync(business.Id, cancellationToken);
        // A sessão do usuário (Customer, mesmo Redis) guarda as unidades dele
        await _cache.UserProfileChangedAsync(command.OwnerUserId, cancellationToken);

        _logger.LogInformation("Organização {Organization} criada pelo usuário {User}.", business.Id, command.OwnerUserId);
        return new CreateOrganizationResult(business.Id, Created: true);
    }

    /// <summary>Já existe com esse id: só devolve se é do mesmo dono (outro dono = chave reaproveitada).</summary>
    private async Task<CreateOrganizationResult?> ExistingAsync(CreateOrganizationCommand command, CancellationToken ct)
    {
        if (!await _businesses.ExistsAsync(command.OrganizationId, ct)) return null;
        if (!await _businesses.IsOwnerAsync(command.OrganizationId, command.OwnerUserId, ct))
            throw new DomainException("Esta organização já existe e pertence a outro usuário.");
        return new CreateOrganizationResult(command.OrganizationId, Created: false);
    }
}
