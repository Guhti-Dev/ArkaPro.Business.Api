using ArkaPro.Business.Application.Caching;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Contracts;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Interfaces;
using ArkaPro.Business.Domain.Entity.Document;
using BizProfile = ArkaPro.Business.Domain.Entity.Business.BusinessProfile;
using BizTaxRegime = ArkaPro.Business.Domain.Entity.Business.TaxRegime;
using ArkaPro.Business.Domain.Interfaces;

namespace ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Handlers;

public class UpsertBusinessProfileHandler : IUpsertBusinessProfileHandler
{
    private readonly ICacheInvalidator _invalidator;
    private readonly IBusinessProfileRepository _repo;
    private readonly IUnitOfWork _uow;

    public UpsertBusinessProfileHandler(IBusinessProfileRepository repo, IUnitOfWork uow, ICacheInvalidator invalidator)
    {
        _repo = repo;
        _uow  = uow;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(
        UpsertBusinessProfileCommand cmd, CancellationToken cancellationToken = default)
    {
        BizTaxRegime? taxRegime = cmd.TaxRegime is not null
            && Enum.TryParse<BizTaxRegime>(cmd.TaxRegime, ignoreCase: true, out var parsed)
            ? parsed : null;

        var profile = await _repo.GetByBusinessIdAsync(cmd.BusinessId, cancellationToken);
        if (profile is null)
        {
            profile = BizProfile.Create(cmd.BusinessId, cmd.Name);
            await _repo.AddAsync(profile, cancellationToken);
        }
        else
        {
            profile.Update(cmd.Name, taxRegime);
        }

        if (!string.IsNullOrWhiteSpace(cmd.DocumentNumber)
            && Enum.TryParse<DocumentType>(cmd.DocumentType, ignoreCase: true, out var docType))
        {
            await _repo.UpsertDocumentAsync(cmd.BusinessId, cmd.DocumentNumber, docType, cancellationToken);
        }

        var hasAddress = !string.IsNullOrWhiteSpace(cmd.PostalCode)
                      || !string.IsNullOrWhiteSpace(cmd.Street)
                      || !string.IsNullOrWhiteSpace(cmd.City);
        if (hasAddress)
        {
            await _repo.UpsertAddressAsync(
                cmd.BusinessId,
                cmd.PostalCode, cmd.Street, cmd.AddressNumber,
                cmd.Complement, cmd.Neighborhood, cmd.City, cmd.State,
                cancellationToken);
        }

        // Contatos (telefone/e-mail) agora vivem em BusinessContacts → Contact,
        // não mais como colunas no BusinessProfile.
        await _repo.UpsertContactsAsync(cmd.BusinessId, cmd.Phone, cmd.Email, cancellationToken);

        await _uow.CommitAsync(cancellationToken);
        await _invalidator.BrandingChangedAsync(cmd.BusinessId, cancellationToken);
    }
}
