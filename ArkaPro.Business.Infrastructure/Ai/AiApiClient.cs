using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Domain.Exceptions;

namespace ArkaPro.Business.Infrastructure.Ai;

/// <summary>
/// arkapro-ia-api (rede interna). Na VPS: Ia__BaseUrl=http://arkapro-ia-api:8080 e Ia__ApiKey
/// (= Internal__ApiKey de lá; a IA usa a mesma chave para chamar as rotas api/internal/ai/*).
/// </summary>
public class IaSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
}

/// <summary>Cliente da API de IA. Recusa de regra (400) → DomainException com a mensagem de lá.</summary>
public class AiApiClient : IAiGateway
{
    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    private readonly HttpClient _http;
    private readonly IaSettings _settings;
    private readonly ILogger<AiApiClient> _logger;

    public AiApiClient(HttpClient http, IOptions<IaSettings> settings, ILogger<AiApiClient> logger)
    {
        _http     = http;
        _settings = settings.Value;
        _logger   = logger;
    }

    public Task<AiCheckResult> CheckBudgetAnalysisAsync(Guid businessId, string cacheKey, string instruction, CancellationToken cancellationToken = default)
        => SendAsync<AiCheckResult>(HttpMethod.Post, "internal/budget-analyses/check",
            new { businessId, cacheKey, instruction }, cancellationToken);

    public Task<AiCreateResult> CreateBudgetAnalysisAsync(AiCreateAnalysis request, CancellationToken cancellationToken = default)
        => SendAsync<AiCreateResult>(HttpMethod.Post, "internal/budget-analyses", request, cancellationToken);

    public Task<AiAnalysis> GetBudgetAnalysisAsync(Guid id, Guid businessId, CancellationToken cancellationToken = default)
        => SendAsync<AiAnalysis>(HttpMethod.Get, $"internal/budget-analyses/{id}?businessId={businessId}", null, cancellationToken);

    public Task<AiPurgeResult> PurgeBusinessAsync(Guid businessId, bool execute, CancellationToken cancellationToken = default)
        => execute
            ? SendAsync<AiPurgeResult>(HttpMethod.Delete, $"internal/businesses/{businessId}", null, cancellationToken)
            : SendAsync<AiPurgeResult>(HttpMethod.Get, $"internal/businesses/{businessId}/data", null, cancellationToken);

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        if (_http.BaseAddress is null)
            throw new AiServiceException("O orçamento com IA não está configurado no servidor (Ia:BaseUrl).");

        HttpResponseMessage res;
        try
        {
            using var req = new HttpRequestMessage(method, path);
            req.Headers.Add("X-Api-Key", _settings.ApiKey);
            if (body is not null) req.Content = JsonContent.Create(body, options: Json);
            res = await _http.SendAsync(req, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "API de IA indisponível ({Method} {Path}).", method, path);
            throw new AiServiceException("O serviço de IA está indisponível no momento. Tente novamente em instantes.", ex);
        }

        using (res)
        {
            if (res.IsSuccessStatusCode)
                return await res.Content.ReadFromJsonAsync<T>(Json, ct)
                       ?? throw new AiServiceException("O serviço de IA devolveu uma resposta vazia.");

            var title = await TitleAsync(res, ct);
            switch (res.StatusCode)
            {
                case HttpStatusCode.BadRequest:
                    throw new DomainException(title ?? "Pedido recusado pelo serviço de IA.");
                case HttpStatusCode.NotFound:
                    throw new NotFoundException(title ?? "Análise não encontrada.");
                case HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden:
                    _logger.LogError("API de IA recusou a chave (HTTP {Status}). Confira Ia__ApiKey = Internal__ApiKey da IA.", (int)res.StatusCode);
                    throw new AiServiceException("O serviço de IA está indisponível no momento. Tente novamente em instantes.");
                default:
                    _logger.LogWarning("API de IA HTTP {Status} em {Method} {Path}: {Title}", (int)res.StatusCode, method, path, title);
                    // 502 = a IA respondeu com erro; 503 = a IA não confirmou o limite (manager fora): a mensagem de lá serve ao usuário
                    throw new AiServiceException(title is not null && (int)res.StatusCode is 502 or 503
                        ? title
                        : "O serviço de IA está indisponível no momento. Tente novamente em instantes.");
            }
        }
    }

    private static async Task<string?> TitleAsync(HttpResponseMessage res, CancellationToken ct)
    {
        try
        {
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
            return doc.RootElement.TryGetProperty("title", out var t) ? t.GetString() : null;
        }
        catch (JsonException) { return null; }
    }
}
