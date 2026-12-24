using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Infrastructure.Caching;

/// <summary>Cache desligado: toda leitura vai direto ao banco.</summary>
public sealed class NoOpCacheService : ICacheService, ICacheHealth
{
    public bool Enabled => false;
    public bool Available => false;
    public string Description => "desligado";
    public IReadOnlyDictionary<string, CacheCounter> Stats { get; } = new Dictionary<string, CacheCounter>();
    public long Bypassed => 0;

    public Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan ttl, CancellationToken cancellationToken = default)
        => factory(cancellationToken);

    public Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan ttl, Func<T, bool> shouldCache, CancellationToken cancellationToken = default)
        => factory(cancellationToken);

    public Task RemoveAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) => Task.FromResult<T?>(default);

    public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<bool> TryAcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<long> GetVersionAsync(Guid businessId, CacheArea area, CancellationToken cancellationToken = default) => Task.FromResult(0L);

    public Task BumpVersionsAsync(Guid businessId, IEnumerable<CacheArea> areas, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
