using ArkaPro.Business.Domain.Entity.Business;

namespace ArkaPro.Business.Domain.Interfaces;

public interface IBusinessOnboardingRepository
{
    /// <summary>Onboarding da empresa (rastreado); null = empresa de antes do onboarding.</summary>
    Task<BusinessOnboarding?> GetAsync(Guid businessId, CancellationToken cancellationToken = default);
    Task AddAsync(BusinessOnboarding onboarding, CancellationToken cancellationToken = default);
}
