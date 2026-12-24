namespace ArkaPro.Business.Application.Interfaces;

/// <summary>Áreas com versão própria por empresa — subir a versão invalida tudo da área de uma vez.</summary>
public enum CacheArea
{
    /// <summary>Orçamentos: listas, painel, relatórios e detalhes.</summary>
    Budgets,
    /// <summary>Clientes (também mexe em orçamentos, que mostram o nome do cliente).</summary>
    Clients,
    /// <summary>Serviços e categorias.</summary>
    Catalog,
    /// <summary>Divisões do orçamento (ambientes, seções…).</summary>
    Sections,
    /// <summary>Marca: perfil, logo, frase, configurações do orçamento, imagens de serviço.</summary>
    Branding,
    /// <summary>Plano e pagamentos da empresa (comprovantes), vindos do painel.</summary>
    Billing,
}

/// <summary>
/// Cache de leituras (cache-aside). Toda falha do cache é absorvida: sem Redis,
/// <see cref="GetOrSetAsync{T}"/> simplesmente executa a consulta — o cache nunca
/// impede a operação. Chaves são lógicas; prefixo de ambiente e epoch ficam por
/// conta da implementação.
/// </summary>
public interface ICacheService
{
    /// <summary>Devolve do cache ou executa <paramref name="factory"/> e guarda o resultado por <paramref name="ttl"/>.</summary>
    Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan ttl, CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual ao anterior, mas só guarda quando <paramref name="shouldCache"/> aprovar o valor
    /// (ex.: análise da IA só depois de concluída — antes disso ela ainda muda).
    /// </summary>
    Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan ttl, Func<T, bool> shouldCache, CancellationToken cancellationToken = default);

    Task RemoveAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default);

    /// <summary>Lê uma chave (default se não houver ou se o Redis estiver fora). Nunca lança.</summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>Grava uma chave por <paramref name="ttl"/>. Nunca lança (sem Redis, não faz nada).</summary>
    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default);

    /// <summary>
    /// Trava curta (SET NX, expira sozinha em <paramref name="ttl"/>), ex.: contra clique duplo.
    /// false = alguém já está com ela. Sem Redis devolve true (nunca bloqueia por causa do cache).
    /// </summary>
    Task<bool> TryAcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default);

    /// <summary>Versão atual da área da empresa (0 quando ainda não houve mudança ou sem cache).</summary>
    Task<long> GetVersionAsync(Guid businessId, CacheArea area, CancellationToken cancellationToken = default);

    /// <summary>Invalida tudo da área da empresa (as chaves antigas expiram sozinhas pelo TTL).</summary>
    Task BumpVersionsAsync(Guid businessId, IEnumerable<CacheArea> areas, CancellationToken cancellationToken = default);
}

/// <summary>Estado do cache para o health check (Redis fora = API degradada, não fora do ar).</summary>
public interface ICacheHealth
{
    bool Enabled { get; }
    bool Available { get; }
    /// <summary>Ex.: "Redis (arka:prd)" ou "desligado".</summary>
    string Description { get; }
    /// <summary>Acertos/faltas por tipo de dado desde que a API subiu.</summary>
    IReadOnlyDictionary<string, CacheCounter> Stats { get; }
    /// <summary>Leituras que foram direto ao banco porque o Redis estava indisponível.</summary>
    long Bypassed { get; }
}

public record CacheCounter(long Hits, long Misses)
{
    public double HitRate => Hits + Misses == 0 ? 0 : Math.Round(100.0 * Hits / (Hits + Misses), 1);
}
