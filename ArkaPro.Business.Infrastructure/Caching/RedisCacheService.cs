using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Infrastructure.Settings;
using StackExchange.Redis;

namespace ArkaPro.Business.Infrastructure.Caching;

/// <summary>
/// Cache-aside em Redis, sempre em modo "fail-open": qualquer erro, timeout ou
/// Redis fora → a leitura vai ao banco e a operação segue.
///
/// - Conexão preguiçosa e com reconexão automática (abortConnect=false).
/// - Circuit breaker: após falhas seguidas, pula o Redis por um tempo (sem pagar
///   timeout a cada requisição).
/// - Epoch: entra em toda chave; quando o Redis volta de uma queda, o epoch sobe e
///   todo o cache anterior (que pode ter perdido invalidações) é descartado.
/// - Anti-estouro: num cache miss concorrente da mesma chave, só uma requisição
///   vai ao banco.
/// </summary>
public sealed class RedisCacheService : ICacheService, ICacheHealth, IDisposable
{
    private const int FailureThreshold = 3;
    private static readonly TimeSpan OpenDuration    = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan EpochRefresh    = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan LogThrottle     = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions Json = CreateJson();

    private readonly RedisSettings _settings;
    private readonly ILogger<RedisCacheService> _logger;
    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private readonly SemaphoreSlim[] _keyLocks = Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    private ConnectionMultiplexer? _mux;
    private int _consecutiveFailures;
    private long _openUntilTicks;          // circuito aberto até (UTC ticks)
    private int _degraded;                 // 1 = alguma invalidação se perdeu desde a última recuperação
    private long _epoch = -1;
    private long _epochLoadedAtTicks;
    private long _lastLogTicks;
    private long _bypassed;
    private readonly ConcurrentDictionary<string, long[]> _counters = new();   // [hits, misses] por tipo de dado

    public RedisCacheService(IOptions<RedisSettings> settings, ILogger<RedisCacheService> logger)
    {
        _settings = settings.Value;
        _logger   = logger;
    }

    public bool Enabled => true;
    public bool Available => _mux?.IsConnected == true && !CircuitOpen;
    public string Description => $"Redis ({_settings.KeyPrefix})";
    public long Bypassed => Interlocked.Read(ref _bypassed);

    public IReadOnlyDictionary<string, CacheCounter> Stats =>
        _counters.ToDictionary(kv => kv.Key, kv => new CacheCounter(Interlocked.Read(ref kv.Value[0]), Interlocked.Read(ref kv.Value[1])));

    /// <summary>Tipo de dado da chave lógica: "v1:biz:{id}:budgets:…" → "budgets"; "v1:uom:all" → "uom".</summary>
    private static string Kind(string key)
    {
        var parts = key.Split(':');
        return parts.Length > 3 && parts[1] == "biz" ? parts[3] : parts.Length > 1 ? parts[1] : key;
    }

    private void Count(string key, bool hit) =>
        Interlocked.Increment(ref _counters.GetOrAdd(Kind(key), _ => new long[2])[hit ? 0 : 1]);

    private bool CircuitOpen => DateTime.UtcNow.Ticks < Interlocked.Read(ref _openUntilTicks);

    // ── Leitura com cache ───────────────────────────────────────────────────

    public Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan ttl, CancellationToken cancellationToken = default)
        => GetOrSetAsync(key, factory, ttl, _ => true, cancellationToken);

    public async Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan ttl, Func<T, bool> shouldCache, CancellationToken cancellationToken = default)
    {
        var db = await TryGetDatabaseAsync();
        if (db is null) { Interlocked.Increment(ref _bypassed); return await factory(cancellationToken); }

        string fullKey;
        try
        {
            fullKey = await FullKeyAsync(db, key);
            var cached = await db.StringGetAsync(fullKey);
            if (TryRead(cached, fullKey, out T? hit)) { Succeeded(); Count(key, true); return hit!; }
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            Failed(ex);
            return await factory(cancellationToken);
        }

        // Miss: uma requisição por chave vai ao banco; as concorrentes esperam e leem o cache
        var gate = _keyLocks[(uint)fullKey.GetHashCode() % _keyLocks.Length];
        await gate.WaitAsync(cancellationToken);
        try
        {
            try
            {
                var again = await db.StringGetAsync(fullKey);
                if (TryRead(again, fullKey, out T? hit)) { Count(key, true); return hit!; }
            }
            catch (Exception ex) when (IsCacheFailure(ex))
            {
                Failed(ex);
                return await factory(cancellationToken);
            }

            Count(key, false);
            var value = await factory(cancellationToken);   // erros do banco/regra sobem normalmente (não são cacheados)
            if (!shouldCache(value)) return value;
            try
            {
                await db.StringSetAsync(fullKey, JsonSerializer.SerializeToUtf8Bytes(value, Json), ttl);
                Succeeded();
            }
            catch (Exception ex) when (IsCacheFailure(ex))
            {
                Failed(ex);
            }
            return value;
        }
        finally
        {
            gate.Release();
        }
    }

    // ── Leitura e gravação diretas (ex.: última resposta boa de um serviço) ─

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var db = await TryGetDatabaseAsync();
        if (db is null) return default;
        try
        {
            var fullKey = await FullKeyAsync(db, key);
            var value = await db.StringGetAsync(fullKey);
            Succeeded();
            return TryRead(value, fullKey, out T? result) ? result : default;
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            Failed(ex);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        var db = await TryGetDatabaseAsync();
        if (db is null) return;
        try
        {
            await db.StringSetAsync(await FullKeyAsync(db, key), JsonSerializer.SerializeToUtf8Bytes(value, Json), ttl);
            Succeeded();
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            Failed(ex);
        }
    }

    public async Task<bool> TryAcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        var db = await TryGetDatabaseAsync();
        if (db is null) return true;
        try
        {
            var taken = await db.StringSetAsync(await FullKeyAsync(db, key), "1", ttl, When.NotExists);
            Succeeded();
            return taken;
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            Failed(ex);
            return true;
        }
    }

    // ── Invalidação ─────────────────────────────────────────────────────────

    public async Task RemoveAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        var db = await TryGetDatabaseAsync();
        if (db is null) { MarkDegraded(); return; }
        try
        {
            var epoch = await EpochAsync(db);
            var redisKeys = keys.Select(k => (RedisKey)Prefixed(epoch, k)).ToArray();
            if (redisKeys.Length > 0) await db.KeyDeleteAsync(redisKeys);
            Succeeded();
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            MarkDegraded();
            Failed(ex);
        }
    }

    public async Task<long> GetVersionAsync(Guid businessId, CacheArea area, CancellationToken cancellationToken = default)
    {
        var db = await TryGetDatabaseAsync();
        if (db is null) return 0;
        try
        {
            var v = await db.StringGetAsync(VersionKey(businessId, area));
            return v.HasValue && long.TryParse(v.ToString(), out var n) ? n : 0;
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            Failed(ex);
            return 0;
        }
    }

    public async Task BumpVersionsAsync(Guid businessId, IEnumerable<CacheArea> areas, CancellationToken cancellationToken = default)
    {
        var db = await TryGetDatabaseAsync();
        if (db is null) { MarkDegraded(); return; }   // ao voltar, o epoch descarta o cache que perdeu esta invalidação
        try
        {
            // Versões não têm TTL: com "maxmemory-policy volatile-lru" o Redis só descarta
            // chaves com prazo (os dados), nunca uma versão — que, se sumisse, voltaria a 0.
            foreach (var area in areas.Distinct())
                await db.StringIncrementAsync(VersionKey(businessId, area));
            Succeeded();
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            MarkDegraded();
            Failed(ex);
        }
    }

    // ── Conexão, circuito e epoch ───────────────────────────────────────────

    private async Task<IDatabase?> TryGetDatabaseAsync()
    {
        if (CircuitOpen) return null;
        try
        {
            if (_mux is null)
            {
                await _connectLock.WaitAsync();
                try
                {
                    if (_mux is null)
                    {
                        var options = ConfigurationOptions.Parse(_settings.ConnectionString!);
                        options.AbortOnConnectFail = false;     // reconecta sozinho em segundo plano
                        options.ConnectTimeout = 2000;
                        options.SyncTimeout = 300;
                        options.AsyncTimeout = 300;
                        options.ConnectRetry = 2;
                        _mux = await ConnectionMultiplexer.ConnectAsync(options);
                    }
                }
                finally { _connectLock.Release(); }
            }

            if (!_mux.IsConnected) { OpenCircuitIfNeeded(); return null; }

            var db = _mux.GetDatabase();
            if (Interlocked.Exchange(ref _degraded, 0) == 1) await RecoverAsync(db);
            return db;
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            Failed(ex);
            return null;
        }
    }

    /// <summary>Voltou depois de perder invalidações → descarta todo o cache anterior (pode estar velho).</summary>
    private async Task RecoverAsync(IDatabase db)
    {
        try
        {
            var epoch = await db.StringIncrementAsync(EpochKey);
            Interlocked.Exchange(ref _epoch, epoch);
            Interlocked.Exchange(ref _epochLoadedAtTicks, DateTime.UtcNow.Ticks);
            _logger.LogInformation("Redis disponível de novo; cache anterior descartado (epoch {Epoch}).", epoch);
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            MarkDegraded();
            Failed(ex);
        }
    }

    private async Task<long> EpochAsync(IDatabase db)
    {
        var loadedAt = Interlocked.Read(ref _epochLoadedAtTicks);
        var epoch = Interlocked.Read(ref _epoch);
        if (epoch >= 0 && DateTime.UtcNow.Ticks - loadedAt < EpochRefresh.Ticks) return epoch;

        var v = await db.StringGetAsync(EpochKey);
        epoch = v.HasValue && long.TryParse(v.ToString(), out var n) ? n : 0;
        Interlocked.Exchange(ref _epoch, epoch);
        Interlocked.Exchange(ref _epochLoadedAtTicks, DateTime.UtcNow.Ticks);
        return epoch;
    }

    private async Task<string> FullKeyAsync(IDatabase db, string key) => Prefixed(await EpochAsync(db), key);

    private string Prefixed(long epoch, string key) => $"{_settings.KeyPrefix}:e{epoch}:{key}";
    private string EpochKey => $"{_settings.KeyPrefix}:epoch";
    private string VersionKey(Guid businessId, CacheArea area) => $"{_settings.KeyPrefix}:ver:{businessId}:{area.ToString().ToLowerInvariant()}";

    private void Succeeded() => Interlocked.Exchange(ref _consecutiveFailures, 0);

    private void Failed(Exception ex)
    {
        OpenCircuitIfNeeded();
        LogThrottled(ex);
    }

    private void MarkDegraded() => Interlocked.Exchange(ref _degraded, 1);

    private void OpenCircuitIfNeeded()
    {
        if (Interlocked.Increment(ref _consecutiveFailures) < FailureThreshold) return;
        Interlocked.Exchange(ref _openUntilTicks, DateTime.UtcNow.Add(OpenDuration).Ticks);
        Interlocked.Exchange(ref _consecutiveFailures, 0);
    }

    private void LogThrottled(Exception ex)
    {
        var now = DateTime.UtcNow.Ticks;
        var last = Interlocked.Read(ref _lastLogTicks);
        if (now - last < LogThrottle.Ticks || Interlocked.CompareExchange(ref _lastLogTicks, now, last) != last) return;
        _logger.LogWarning(ex, "Redis indisponível; seguindo sem cache (leituras vão direto ao banco).");
    }

    private bool TryRead<T>(RedisValue value, string fullKey, out T? result)
    {
        result = default;
        if (!value.HasValue) return false;
        try
        {
            result = JsonSerializer.Deserialize<T>((byte[])value!, Json);
            return true;
        }
        catch (JsonException ex)
        {
            // Formato antigo/corrompido: trata como miss (o valor novo sobrescreve)
            _logger.LogWarning(ex, "Valor de cache ilegível em {Key}; ignorado.", fullKey);
            return false;
        }
    }

    private static bool IsCacheFailure(Exception ex) =>
        ex is RedisException or RedisTimeoutException or RedisConnectionException or TimeoutException or ObjectDisposedException;

    private static JsonSerializerOptions CreateJson()
    {
        var o = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        o.Converters.Add(new JsonStringEnumConverter());
        return o;
    }

    public void Dispose()
    {
        _mux?.Dispose();
        _connectLock.Dispose();
        foreach (var l in _keyLocks) l.Dispose();
    }
}
