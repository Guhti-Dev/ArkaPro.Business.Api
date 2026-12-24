using Microsoft.EntityFrameworkCore;
using ArkaPro.Business.Domain.Entity.Business;
using ArkaPro.Business.Domain.Interfaces;
using ArkaPro.Business.Infrastructure.Persistence;

namespace ArkaPro.Business.Infrastructure.Repositories;

public class BusinessOnboardingRepository : IBusinessOnboardingRepository
{
    private readonly AppDbContext _context;

    public BusinessOnboardingRepository(AppDbContext context) => _context = context;

    public Task<BusinessOnboarding?> GetAsync(Guid businessId, CancellationToken cancellationToken = default)
        => _context.BusinessOnboardings.FirstOrDefaultAsync(o => o.BusinessId == businessId, cancellationToken);

    public async Task AddAsync(BusinessOnboarding onboarding, CancellationToken cancellationToken = default)
        => await _context.BusinessOnboardings.AddAsync(onboarding, cancellationToken);
}
