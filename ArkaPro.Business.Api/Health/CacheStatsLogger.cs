using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Health;

/// <summary>
/// Registra no log o estado do cache ao subir e, a cada 5 minutos, os acertos/faltas
/// por tipo de dado — para ver em produção que o cache está trabalhando.
/// </summary>
public sealed class CacheStatsLogger : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    private readonly ICacheHealth _cache;
    private readonly ILogger<CacheStatsLogger> _logger;

    public CacheStatsLogger(ICacheHealth cache, ILogger<CacheStatsLogger> logger)
    {
        _cache  = cache;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Cache: {Description}.", _cache.Description);
        if (!_cache.Enabled) return;

        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var stats = _cache.Stats;
            if (stats.Count == 0 && _cache.Bypassed == 0) continue;
            var summary = string.Join(" | ", stats.OrderBy(s => s.Key)
                .Select(s => $"{s.Key}: {s.Value.Hits} acertos / {s.Value.Misses} faltas ({s.Value.HitRate}%)"));
            _logger.LogInformation("Cache ({State}) desde a subida — {Summary}; direto ao banco por Redis fora: {Bypassed}",
                _cache.Available ? "disponível" : "INDISPONÍVEL", summary, _cache.Bypassed);
        }
    }
}
