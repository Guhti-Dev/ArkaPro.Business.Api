using Microsoft.Extensions.Diagnostics.HealthChecks;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Health;

/// <summary>Redis fora deixa a API "Degraded" (mais lenta, sem cache), nunca "Unhealthy".</summary>
public class CacheHealthCheck : IHealthCheck
{
    private readonly ICacheHealth _cache;

    public CacheHealthCheck(ICacheHealth cache) => _cache = cache;

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!_cache.Enabled) return Task.FromResult(HealthCheckResult.Healthy("Cache desligado."));

        // Acertos/faltas por tipo de dado, para conferir a cobertura em produção
        var data = new Dictionary<string, object>
        {
            ["cache"] = _cache.Description,
            ["diretoAoBancoPorRedisFora"] = _cache.Bypassed,
        };
        foreach (var (kind, c) in _cache.Stats.OrderBy(s => s.Key))
            data[kind] = $"{c.Hits} acertos / {c.Misses} faltas ({c.HitRate}%)";

        return Task.FromResult(_cache.Available
            ? HealthCheckResult.Healthy("Redis disponível.", data)
            : HealthCheckResult.Degraded("Redis indisponível; leituras indo direto ao banco.", data: data));
    }
}
