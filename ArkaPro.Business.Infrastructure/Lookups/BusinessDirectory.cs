using Microsoft.EntityFrameworkCore;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Domain.Entity.Contact;
using ArkaPro.Business.Infrastructure.Persistence;

namespace ArkaPro.Business.Infrastructure.Lookups;

/// <summary>Unidade e a empresa dona (o Order usa no link público, no e-mail e na checagem de acesso).</summary>
public sealed record UnitInfoDto(Guid OperationalUnitId, Guid BusinessId, string BusinessName, string BusinessType, string? City, string? State);

/// <summary>Vínculo do usuário com uma unidade (a sessão do app, montada no Customer).</summary>
public sealed record UserUnitDto(Guid OperationalUnitId, Guid BusinessId, string Type, bool IsPrimary, string BusinessType);

/// <summary>Organização de que o usuário faz parte (o App.Api lista e confere a troca da ativa).</summary>
public sealed record UserOrganizationDto(Guid OrganizationId, string Name, string Type, string? LogoKey, string Role, bool IsOwner, bool IsPrimary);

public sealed record BusinessCardAddressDto(string? PostalCode, string? PublicPlace, string? Number, string? Complement, string? Neighborhood, string? City, string? State, string? Country);

/// <summary>Dados cadastrais da empresa como o orçamento mostra (snapshot, PDF, e-mail, distância).</summary>
public sealed record BusinessCardDto(
    Guid BusinessId,
    string Name,
    string BusinessType,
    string? TaxRegime,
    string? LogoKey,
    string? DocumentNumber,
    string? DocumentType,
    string? Phone,
    string? Email,
    BusinessCardAddressDto? Address);

/// <summary>Leituras das rotas internas (Customer, Order e Financial consultam daqui).</summary>
public sealed class BusinessDirectory : IFinancialDirectory
{
    private readonly AppDbContext _db;
    public BusinessDirectory(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Guid>> GetOperationalUnitsAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        await _db.OperationalUnits.AsNoTracking().Where(o => o.BusinessId == businessId).Select(o => o.Id).ToListAsync(cancellationToken);

    public async Task<UnitInfoDto?> GetUnitAsync(Guid operationalUnitId, CancellationToken ct)
    {
        var unit = await _db.OperationalUnits.AsNoTracking()
            .Where(ou => ou.Id == operationalUnitId)
            .Select(ou => new
            {
                ou.Id,
                ou.BusinessId,
                // Nome vive em BusinessProfile.Name — "Empresa" só se o perfil faltar
                BusinessName = ou.Business!.Profile != null ? ou.Business.Profile.Name : "Empresa",
                BusinessType = ou.Business.BusinessType,
                City  = ou.Address != null ? ou.Address.City : null,
                State = ou.Address != null ? ou.Address.State : null,
            })
            .FirstOrDefaultAsync(ct);
        return unit is null ? null : new UnitInfoDto(unit.Id, unit.BusinessId, unit.BusinessName, unit.BusinessType.ToString(), unit.City, unit.State);
    }

    /// <summary>Usuários ativos da unidade (avisos do orçamento). O "ativo" do usuário em si o Customer confere.</summary>
    public async Task<List<Guid>> GetStaffUserIdsAsync(Guid operationalUnitId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return await _db.StaffOperationalUnits.AsNoTracking()
            .Where(l => l.OperationalUnitId == operationalUnitId && (l.EndDate == null || l.EndDate > now) && l.Staff!.IsActive)
            .Select(l => l.Staff!.UserId)
            .Distinct()
            .ToListAsync(ct);
    }

    public async Task<List<UserUnitDto>> GetUserUnitsAsync(Guid userId, CancellationToken ct)
    {
        var rows = await _db.StaffOperationalUnits.AsNoTracking()
            .Where(l => l.Staff!.UserId == userId && l.OperationalUnit != null)
            .Select(l => new
            {
                l.OperationalUnitId,
                l.OperationalUnit!.BusinessId,
                l.OperationalUnit.OperationalUnitType,
                l.IsPrimary,
                BusinessType = l.OperationalUnit.Business!.BusinessType,
            })
            .ToListAsync(ct);
        return rows.Select(r => new UserUnitDto(r.OperationalUnitId, r.BusinessId, r.OperationalUnitType.ToString(), r.IsPrimary ?? false, r.BusinessType.ToString())).ToList();
    }

    /// <summary>
    /// Organizações do usuário: os vínculos ativos do colaborador agrupados por empresa. Dono se
    /// algum vínculo é Owner; principal se algum vínculo é o principal.
    /// </summary>
    public async Task<List<UserOrganizationDto>> GetUserOrganizationsAsync(Guid userId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var rows = await _db.StaffOperationalUnits.AsNoTracking()
            .Where(l => l.Staff!.UserId == userId && l.Staff.IsActive && l.OperationalUnit != null
                        && (l.EndDate == null || l.EndDate > now) && l.OperationalUnit.Business!.IsActive)
            .Select(l => new
            {
                l.OperationalUnit!.BusinessId,
                Name   = l.OperationalUnit.Business!.Profile != null ? l.OperationalUnit.Business.Profile.Name : "Empresa",
                Logo   = l.OperationalUnit.Business.Profile != null ? l.OperationalUnit.Business.Profile.LogoUrl : null,
                Type   = l.OperationalUnit.Business.BusinessType,
                l.Role,
                l.IsPrimary,
                l.CreatedAt,
            })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.BusinessId)
            .Select(g =>
            {
                var first = g.First();
                var isOwner = g.Any(r => r.Role == Domain.Entity.Staff.StaffRole.Owner);
                var role = isOwner ? "Owner" : (g.Select(r => r.Role).FirstOrDefault(r => r is not null)?.ToString() ?? "Other");
                return (Item: new UserOrganizationDto(g.Key, first.Name, first.Type.ToString(), first.Logo, role, isOwner, g.Any(r => r.IsPrimary == true)),
                        Since: g.Min(r => r.CreatedAt));
            })
            .OrderByDescending(x => x.Item.IsPrimary).ThenBy(x => x.Since)
            .Select(x => x.Item)
            .ToList();
    }

    public async Task<BusinessCardDto?> GetCardAsync(Guid businessId, CancellationToken ct)
    {
        var business = await _db.Businesses.AsNoTracking()
            .Include(b => b.Profile)
            .Include(b => b.BusinessDocuments).ThenInclude(d => d.Document)
            .Include(b => b.BusinessAddresses).ThenInclude(a => a.Address)
            .Include(b => b.BusinessContacts).ThenInclude(c => c.Contact)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.Id == businessId, ct);
        if (business is null) return null;

        var doc  = business.BusinessDocuments.FirstOrDefault()?.Document;
        var addr = business.BusinessAddresses.FirstOrDefault()?.Address;
        var contacts = business.BusinessContacts.Select(c => c.Contact).Where(c => c is not null).ToList();
        return new BusinessCardDto(
            business.Id,
            business.Profile?.Name ?? "Empresa",
            business.BusinessType.ToString(),
            business.Profile?.TaxRegime?.ToString(),
            business.Profile?.LogoUrl,
            doc?.Number,
            doc?.Type.ToString(),
            contacts.FirstOrDefault(c => c!.Type == ContactType.Phone)?.Value,
            contacts.FirstOrDefault(c => c!.Type == ContactType.Email)?.Value,
            addr is null ? null : new BusinessCardAddressDto(addr.PostalCode, addr.PublicPlace, addr.Number, addr.Complement, addr.Neighborhood, addr.City, addr.State, addr.Country));
    }
}
