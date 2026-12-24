namespace ArkaPro.Business.Application.Caching;

/// <summary>
/// O que cada mudança invalida — um lugar só, para a regra não se espalhar pelos
/// handlers. Chamar sempre DEPOIS do commit (nunca antes, para o cache não ser
/// reabastecido com o dado antigo).
/// </summary>
public interface ICacheInvalidator
{
    /// <summary>Orçamento criado/editado/excluído/com status alterado (pode ter criado divisões).</summary>
    Task BudgetChangedAsync(Guid businessId, CancellationToken cancellationToken = default);
    /// <summary>Cliente cadastrado/editado/desativado — listas e painel mostram o nome dele.</summary>
    Task ClientChangedAsync(Guid businessId, CancellationToken cancellationToken = default);
    /// <summary>Serviço ou categoria alterado.</summary>
    Task CatalogChangedAsync(Guid businessId, CancellationToken cancellationToken = default);
    /// <summary>Imagem de serviço trocada: catálogo e o detalhe dos orçamentos (imagem ao vivo).</summary>
    Task ServiceImageChangedAsync(Guid businessId, CancellationToken cancellationToken = default);
    /// <summary>Perfil, logo, frase ou configurações do orçamento.</summary>
    Task BrandingChangedAsync(Guid businessId, CancellationToken cancellationToken = default);
    /// <summary>Divisão renomeada/excluída.</summary>
    Task SectionsChangedAsync(Guid businessId, CancellationToken cancellationToken = default);
    /// <summary>Perfil do usuário logado (nome, foto, e-mail…) ou usuário excluído: perfil e sessão.</summary>
    Task UserProfileChangedAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class CacheInvalidator : ICacheInvalidator
{
    private readonly Interfaces.ICacheService _cache;

    public CacheInvalidator(Interfaces.ICacheService cache) => _cache = cache;

    private Task Bump(Guid biz, CancellationToken ct, params Interfaces.CacheArea[] areas) =>
        _cache.BumpVersionsAsync(biz, areas, ct);

    public Task BudgetChangedAsync(Guid businessId, CancellationToken ct = default) =>
        Bump(businessId, ct, Interfaces.CacheArea.Budgets, Interfaces.CacheArea.Sections);

    public Task ClientChangedAsync(Guid businessId, CancellationToken ct = default) =>
        Bump(businessId, ct, Interfaces.CacheArea.Clients, Interfaces.CacheArea.Budgets);

    public Task CatalogChangedAsync(Guid businessId, CancellationToken ct = default) =>
        Bump(businessId, ct, Interfaces.CacheArea.Catalog);

    public Task ServiceImageChangedAsync(Guid businessId, CancellationToken ct = default) =>
        Bump(businessId, ct, Interfaces.CacheArea.Catalog, Interfaces.CacheArea.Branding);

    public Task BrandingChangedAsync(Guid businessId, CancellationToken ct = default) =>
        Bump(businessId, ct, Interfaces.CacheArea.Branding);

    public Task SectionsChangedAsync(Guid businessId, CancellationToken ct = default) =>
        Bump(businessId, ct, Interfaces.CacheArea.Sections);

    public Task UserProfileChangedAsync(Guid userId, CancellationToken ct = default) =>
        _cache.RemoveAsync([CacheKeys.MyProfile(userId), CacheKeys.Session(userId)], ct);
}
