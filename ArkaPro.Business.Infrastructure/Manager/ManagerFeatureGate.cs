using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Infrastructure.Settings;

namespace ArkaPro.Business.Infrastructure.Manager;

/// <summary>
/// Pergunta ao painel quais recursos estão ligados para a empresa. Resposta do painel fica
/// 60 s no cache (o painel também tem cache e invalida a cada mudança). Painel fora ou não
/// configurado → libera tudo e NÃO guarda no cache (na próxima tenta de novo).
/// </summary>
public class ManagerFeatureGate : IFeatureGate
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

    private readonly HttpClient _http;
    private readonly ManagerSettings _settings;
    private readonly ICacheService _cache;
    private readonly ILogger<ManagerFeatureGate> _logger;

    public ManagerFeatureGate(HttpClient http, IOptions<ManagerSettings> settings, ICacheService cache, ILogger<ManagerFeatureGate> logger)
    {
        _http     = http;
        _settings = settings.Value;
        _cache    = cache;
        _logger   = logger;
    }

    public async Task<bool> IsEnabledAsync(Guid businessId, string featureKey, CancellationToken cancellationToken = default) =>
        (await GetEnabledAsync(businessId, cancellationToken)).Contains(featureKey);

    public async Task<IReadOnlyList<string>> GetEnabledAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.BaseUrl)) return FeatureKeys.All;

        var result = await _cache.GetOrSetAsync($"v1:biz:{businessId}:features",
            ct => FetchAsync(businessId, ct), Ttl, r => r.FromManager, cancellationToken);
        return result.Features;
    }

    private async Task<FeatureSet> FetchAsync(Guid businessId, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"internal/businesses/{businessId}/features");
            request.Headers.Add("X-Api-Key", _settings.ApiKey);
            using var response = await _http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<ManagerResponse>(cancellationToken);
            return new FeatureSet(body?.Features ?? [], FromManager: true);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Fail-open: falha nossa não pode travar o cliente
            _logger.LogWarning(ex, "Painel de gerenciamento indisponível; recursos liberados para a empresa {BusinessId}.", businessId);
            return new FeatureSet(FeatureKeys.All, FromManager: false);
        }
    }

    /// <summary>Como fica no cache.</summary>
    public sealed record FeatureSet(IReadOnlyList<string> Features, bool FromManager);

    private sealed record ManagerResponse(Guid BusinessId, List<string> Features);
}
