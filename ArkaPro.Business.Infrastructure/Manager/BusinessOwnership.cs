using Microsoft.EntityFrameworkCore;
using ArkaPro.Business.Application.Caching;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Domain.Entity.Staff;
using ArkaPro.Business.Infrastructure.Persistence;

namespace ArkaPro.Business.Infrastructure.Manager;

/// <summary>Dono = colaborador com papel Owner em alguma unidade da empresa (quem criou a conta).</summary>
public class BusinessOwnership : IBusinessOwnership
{
    private readonly AppDbContext _db;
    private readonly ICacheService _cache;

    public BusinessOwnership(AppDbContext db, ICacheService cache)
    {
        _db    = db;
        _cache = cache;
    }

    /// <summary>
    /// Em cache por usuário e empresa: o vínculo de responsável só nasce no cadastro (com a
    /// empresa) e some com ela. Usado pela assinatura e pelo onboarding a cada abertura do app.
    /// </summary>
    public Task<bool> IsOwnerAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default) =>
        _cache.GetOrSetAsync(CacheKeys.Owner(userId, businessId), ct => LoadAsync(userId, businessId, ct), CacheTtl.Owner, cancellationToken);

    private Task<bool> LoadAsync(Guid userId, Guid businessId, CancellationToken cancellationToken) =>
        (from s in _db.Staff
         join sou in _db.StaffOperationalUnits on s.Id equals sou.StaffId
         where s.UserId == userId && sou.Role == StaffRole.Owner && sou.OperationalUnit!.BusinessId == businessId
         select sou.StaffId).AnyAsync(cancellationToken);
}
