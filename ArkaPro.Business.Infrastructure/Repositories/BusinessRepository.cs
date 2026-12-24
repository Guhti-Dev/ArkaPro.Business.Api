using Microsoft.EntityFrameworkCore;
using ArkaPro.Business.Domain.Entity.Staff;
using ArkaPro.Business.Domain.Interfaces;
using ArkaPro.Business.Infrastructure.Persistence;
using BusinessEntity = ArkaPro.Business.Domain.Entity.Business.Business;

namespace ArkaPro.Business.Infrastructure.Repositories;

public class BusinessRepository : IBusinessRepository
{
    private readonly AppDbContext _context;
    public BusinessRepository(AppDbContext context) => _context = context;

    public Task<bool> ExistsAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        _context.Businesses.AnyAsync(b => b.Id == businessId, cancellationToken);

    public Task<bool> IsOwnerAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return _context.StaffOperationalUnits.AnyAsync(l =>
            l.Staff!.UserId == userId && l.Staff.IsActive && l.Role == StaffRole.Owner
            && l.OperationalUnit!.BusinessId == businessId && (l.EndDate == null || l.EndDate > now), cancellationToken);
    }

    public Task<Staff?> GetStaffByUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _context.Staff.Include(s => s.OperationalUnits).FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

    public async Task AddAsync(BusinessEntity business, CancellationToken cancellationToken = default) =>
        await _context.Businesses.AddAsync(business, cancellationToken);

    public async Task AddStaffAsync(Staff staff, CancellationToken cancellationToken = default) =>
        await _context.Staff.AddAsync(staff, cancellationToken);
}
