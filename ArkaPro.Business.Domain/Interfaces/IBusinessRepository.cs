namespace ArkaPro.Business.Domain.Interfaces;

public interface IBusinessRepository
{
    Task<bool> ExistsAsync(Guid businessId, CancellationToken cancellationToken = default);
    /// <summary>O usuário é dono (Owner) de alguma unidade ativa da empresa?</summary>
    Task<bool> IsOwnerAsync(Guid businessId, Guid userId, CancellationToken cancellationToken = default);
    /// <summary>Colaborador do usuário (um só por usuário), com os vínculos; null se ainda não existe.</summary>
    Task<Entity.Staff.Staff?> GetStaffByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(Entity.Business.Business business, CancellationToken cancellationToken = default);
    Task AddStaffAsync(Entity.Staff.Staff staff, CancellationToken cancellationToken = default);
}
