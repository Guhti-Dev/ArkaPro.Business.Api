using Microsoft.Extensions.Logging;
using ArkaPro.Business.Application.Caching;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Domain.Entity.Business;
using ArkaPro.Business.Domain.Interfaces;

namespace ArkaPro.Business.Application.Onboarding;

/// <param name="Enabled">Onboarding ligado para a empresa (recurso "app.onboarding" no cadastro).</param>
/// <param name="ShowWelcome">Abrir o modal de boas-vindas: ligado, ainda não visto e só para o responsável.</param>
public sealed record OnboardingState(bool Enabled, bool ShowWelcome);

/// <summary>Onboarding da empresa. Hoje: o modal de boas-vindas do 1º acesso.</summary>
public sealed class OnboardingService
{
    private readonly IBusinessOnboardingRepository _repository;
    private readonly IBusinessOwnership _ownership;
    private readonly IFeatureGate _features;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;
    private readonly ILogger<OnboardingService> _logger;

    public OnboardingService(IBusinessOnboardingRepository repository, IBusinessOwnership ownership, IFeatureGate features,
        IUnitOfWork unitOfWork, ICacheService cache, ILogger<OnboardingService> logger)
    {
        _repository = repository;
        _ownership  = ownership;
        _features   = features;
        _unitOfWork = unitOfWork;
        _cache      = cache;
        _logger     = logger;
    }

    /// <summary>
    /// Logo após o cadastro: pergunta ao painel se o onboarding está ligado e grava a resposta
    /// (vale para sempre nesta empresa). Painel fora → ligado. Nunca derruba o cadastro.
    /// </summary>
    public async Task InitializeAsync(Guid businessId, CancellationToken ct)
    {
        try
        {
            if (await _repository.GetAsync(businessId, ct) is not null) return;
            var enabled = await _features.IsEnabledAsync(businessId, FeatureKeys.Onboarding, ct);
            await _repository.AddAsync(BusinessOnboarding.Create(businessId, enabled), ct);
            await _unitOfWork.CommitAsync(ct);
            if (!enabled) _logger.LogInformation("Onboarding desligado no painel: empresa {BusinessId} criada sem boas-vindas.", businessId);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Não foi possível registrar o onboarding da empresa {BusinessId}.", businessId);
        }
    }

    /// <summary>
    /// Empresa sem registro (criada antes do onboarding): desligado, o modal não abre.
    /// O app pergunta a cada abertura: fica no cache até o responsável fechar o modal.
    /// </summary>
    public Task<OnboardingState> GetAsync(Guid businessId, Guid userId, CancellationToken ct) =>
        _cache.GetOrSetAsync(CacheKeys.Onboarding(businessId, userId), c => LoadAsync(businessId, userId, c), CacheTtl.Reference, ct);

    private async Task<OnboardingState> LoadAsync(Guid businessId, Guid userId, CancellationToken ct)
    {
        var onboarding = await _repository.GetAsync(businessId, ct);
        if (onboarding is null) return new OnboardingState(false, false);
        var show = onboarding.ShouldShowWelcome && await _ownership.IsOwnerAsync(userId, businessId, ct);
        return new OnboardingState(onboarding.Enabled, show);
    }

    /// <summary>O responsável fechou o modal de boas-vindas: não abre mais.</summary>
    public async Task<OnboardingState> DismissWelcomeAsync(Guid businessId, Guid userId, CancellationToken ct)
    {
        var onboarding = await _repository.GetAsync(businessId, ct);
        if (onboarding is not null && await _ownership.IsOwnerAsync(userId, businessId, ct))
        {
            onboarding.MarkWelcomeSeen();
            await _unitOfWork.CommitAsync(ct);
            await _cache.RemoveAsync([CacheKeys.Onboarding(businessId, userId)], ct);
        }
        return await GetAsync(businessId, userId, ct);
    }
}
