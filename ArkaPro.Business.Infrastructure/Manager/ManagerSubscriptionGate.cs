using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Infrastructure.Settings;

namespace ArkaPro.Business.Infrastructure.Manager;

/// <summary>
/// Assinatura da empresa no painel (rota interna). Ordem de busca:
/// <list type="number">
/// <item>Redis <c>subscription</c> (5 min) — quase toda requisição para aqui. O painel limpa a chave a cada
/// mudança (DELETE internal/admin/businesses/{id}/access-cache), então a mudança vale na hora;</item>
/// <item>painel (que também tem cache próprio);</item>
/// <item>painel fora → última resposta boa (<c>subscription:last</c>, 24 h);</item>
/// <item>nada disso → "não verificado": o uso fica BLOQUEADO (503) até conseguir confirmar.</item>
/// </list>
/// Sem Manager:BaseUrl: em produção bloqueia; em Development libera (rodar local sem o painel).
/// </summary>
public class ManagerSubscriptionGate : ISubscriptionGate
{
    private static readonly TimeSpan AccessTtl = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LastTtl   = TimeSpan.FromHours(24);
    private static readonly TimeSpan PlansTtl  = TimeSpan.FromMinutes(10);
    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;
    private const string PlansKey = "v1:manager:plans";
    private static readonly TimeSpan PlanCodeTtl        = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan PlanCodeMissingTtl = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ChargesTtl         = TimeSpan.FromMinutes(1);

    /// <summary>Checagem de acesso e lista de planos: rápidas (o painel tem cache).</summary>
    private static readonly TimeSpan QuickTimeout = TimeSpan.FromSeconds(5);

    public static string AccessKey(Guid businessId)   => $"v1:biz:{businessId}:subscription";
    public static string LastKey(Guid businessId)     => $"v1:biz:{businessId}:subscription:last";
    public static string FeaturesKey(Guid businessId) => $"v1:biz:{businessId}:features";

    private readonly HttpClient _http;
    private readonly ManagerSettings _settings;
    private readonly ICacheService _cache;
    private readonly IManagerLinkStatus _link;
    private readonly ILogger<ManagerSubscriptionGate> _logger;

    public ManagerSubscriptionGate(HttpClient http, IOptions<ManagerSettings> settings, ICacheService cache, IManagerLinkStatus link,
        ILogger<ManagerSubscriptionGate> logger)
    {
        _http          = http;
        _settings      = settings.Value;
        _cache         = cache;
        _link          = link;
        _logger        = logger;
    }

    private bool Configured => !string.IsNullOrWhiteSpace(_settings.BaseUrl);

    /// <summary>Só em Development sem painel configurado.</summary>
    private static BusinessAccess DevOpen => new(true, null, null, null, false, FromManager: false);

    /// <summary>Não deu para confirmar: bloqueia.</summary>
    private static BusinessAccess Unverified => new(false, null, null, null, false, FromManager: false, Verified: false);

    public async Task<BusinessAccess> GetAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        if (!Configured) return _settings.AllowWithoutManager ? DevOpen : Unverified;

        var access = await _cache.GetOrSetAsync(AccessKey(businessId), ct => FetchAccessAsync(businessId, ct), AccessTtl, a => a.FromManager, cancellationToken);
        if (access.FromManager || access.Verified) return access;

        // Painel fora: última resposta boa, se houver
        var last = await _cache.GetAsync<BusinessAccess>(LastKey(businessId), cancellationToken);
        if (last is not null)
        {
            _logger.LogWarning("Painel indisponível; usando a última resposta da assinatura da empresa {BusinessId}.", businessId);
            return last with { FromManager = false };
        }
        return Unverified;
    }

    private async Task<BusinessAccess> FetchAccessAsync(Guid businessId, CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(QuickTimeout);
            using var request = Request(HttpMethod.Get, $"internal/businesses/{businessId}/subscription");
            using var response = await _http.SendAsync(request, timeout.Token);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<ManagerAccess>(Json, cancellationToken)
                ?? throw new InvalidOperationException("Resposta vazia do painel.");
            var access = ToAccess(body);
            _link.Success();
            await _cache.SetAsync(LastKey(businessId), access, LastTtl, cancellationToken);
            return access;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _link.Failure(ex.Message);
            _logger.LogWarning(ex, "Painel de gerenciamento indisponível ao verificar a assinatura da empresa {BusinessId}.", businessId);
            return Unverified;
        }
    }

    public async Task<AppPlans?> ListPlansAsync(CancellationToken cancellationToken = default)
    {
        if (!Configured) return null;
        var result = await _cache.GetOrSetAsync<AppPlans?>(PlansKey, async ct =>
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(QuickTimeout);
                using var request = Request(HttpMethod.Get, "internal/plans");
                using var response = await _http.SendAsync(request, timeout.Token);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<AppPlans>(Json, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Painel de gerenciamento indisponível; não foi possível listar os planos.");
                return null;
            }
        }, PlansTtl, r => r is not null, cancellationToken);
        return result;
    }

    public async Task<SubscribeResult> SubscribeAsync(Guid businessId, string planCode, string cycle, CancellationToken cancellationToken = default)
    {
        if (!Configured) return new SubscribeResult(null, 503, "Assinatura indisponível no momento.");
        try
        {
            using var request = Request(HttpMethod.Post, $"internal/businesses/{businessId}/subscription");
            request.Content = JsonContent.Create(new { planCode, cycle }, options: Json);
            using var response = await _http.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadFromJsonAsync<ManagerAccess>(Json, cancellationToken);
                await InvalidateAsync(businessId, cancellationToken);
                return new SubscribeResult(body is null ? null : ToAccess(body), 200, null);
            }

            var error = await response.Content.ReadFromJsonAsync<ManagerError>(Json, cancellationToken).ConfigureAwait(false);
            var status = (int)response.StatusCode is 400 or 404 ? (int)response.StatusCode : 503;
            return new SubscribeResult(null, status, status == 503 ? "Assinatura indisponível no momento. Tente de novo." : error?.Title ?? "Não foi possível assinar.");
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Painel de gerenciamento indisponível ao assinar (empresa {BusinessId}).", businessId);
            return new SubscribeResult(null, 503, "Assinatura indisponível no momento. Tente de novo.");
        }
    }

    // ── Plano pelo código e pagamentos da empresa ──

    public async Task<ManagerResult<AppPlanDetail>> PlanByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeCode(code);
        if (normalized.Length is 0 or > 30) return ManagerResult<AppPlanDetail>.Fail(404, "Código não encontrado.");
        var key = $"v1:plan-code:{normalized}";
        var cached = await _cache.GetAsync<PlanLookup>(key, cancellationToken);
        if (cached is not null)
            return cached.Plan is null ? ManagerResult<AppPlanDetail>.Fail(404, "Código não encontrado.") : ManagerResult<AppPlanDetail>.Ok(cached.Plan);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(QuickTimeout);
        var result = await SendAsync<AppPlanDetail>(HttpMethod.Get, $"internal/plans/{Uri.EscapeDataString(normalized)}", null, "buscar o plano", timeout.Token);
        if (result.Value is not null) await _cache.SetAsync(key, new PlanLookup(result.Value), PlanCodeTtl, cancellationToken);
        else if (result.Status == 404) await _cache.SetAsync(key, new PlanLookup(null), PlanCodeMissingTtl, cancellationToken);
        return result.Status == 404 ? ManagerResult<AppPlanDetail>.Fail(404, "Código não encontrado.") : result;
    }

    public async Task<ManagerResult<ChargePage>> ListChargesAsync(Guid businessId, int page, CancellationToken cancellationToken = default)
    {
        page = Math.Clamp(page, 1, 1000);
        var version = await _cache.GetVersionAsync(businessId, CacheArea.Billing, cancellationToken);
        var key = $"v1:biz:{businessId}:charges:b{version}:p{page}";
        var cached = await _cache.GetAsync<ChargePage>(key, cancellationToken);
        if (cached is not null) return ManagerResult<ChargePage>.Ok(cached);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(QuickTimeout);
        var result = await SendAsync<ChargePage>(HttpMethod.Get, $"internal/businesses/{businessId}/charges?page={page}&pageSize=10", null,
            "carregar os pagamentos", timeout.Token);
        if (result.Value is not null) await _cache.SetAsync(key, result.Value, ChargesTtl, cancellationToken);
        return result;
    }

    public async Task<ManagerResult<BusinessAccess>> CancelScheduledAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<ManagerAccess>(HttpMethod.Delete, $"internal/businesses/{businessId}/subscription/scheduled", null,
            "desfazer a troca de plano", cancellationToken);
        if (result.Value is null) return ManagerResult<BusinessAccess>.Fail(result.Status, result.Error ?? "Não foi possível concluir.");
        await InvalidateAsync(businessId, cancellationToken);
        return ManagerResult<BusinessAccess>.Ok(ToAccess(result.Value));
    }

    /// <summary>Mesmo formato do painel (PlanCode.Normalize): sem "#" na frente, sem espaços nas pontas, em maiúsculas.</summary>
    private static string NormalizeCode(string? code) => (code ?? string.Empty).Trim().TrimStart('#').Trim().ToUpperInvariant();

    private sealed record PlanLookup(AppPlanDetail? Plan);

    // ── Pagamento (sem cache: cada pedido vai ao painel, que reaproveita o link válido) ──

    public Task<ManagerResult<CheckoutInfo>> CheckoutAsync(Guid businessId, string planCode, string cycle, CancellationToken cancellationToken = default) =>
        SendAsync<CheckoutInfo>(HttpMethod.Post, $"internal/businesses/{businessId}/checkout", new { planCode, cycle }, "gerar o pagamento", cancellationToken);

    public Task<ManagerResult<CheckoutInfo>> RenewalAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        SendAsync<CheckoutInfo>(HttpMethod.Post, $"internal/businesses/{businessId}/renewal", null, "gerar o pagamento da renovação", cancellationToken);

    public async Task<ManagerResult<ChargeInfo>> ConfirmAsync(Guid businessId, Guid chargeId, string? slug, string? transactionNsu, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<ChargeInfo>(HttpMethod.Post, $"internal/businesses/{businessId}/charges/{chargeId}/confirm",
            new { slug, transactionNsu }, "confirmar o pagamento", cancellationToken);
        if (result.Value is { IsPaid: true }) await InvalidateAsync(businessId, cancellationToken);
        return result;
    }

    public async Task<ManagerResult<ChargeInfo>> GetChargeAsync(Guid businessId, Guid chargeId, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<ChargeInfo>(HttpMethod.Get, $"internal/businesses/{businessId}/charges/{chargeId}", null, "consultar o pagamento", cancellationToken);
        if (result.Value is { IsPaid: true }) await InvalidateAsync(businessId, cancellationToken);
        return result;
    }

    private async Task<ManagerResult<T>> SendAsync<T>(HttpMethod method, string path, object? body, string action, CancellationToken cancellationToken) where T : class
    {
        if (!Configured) return ManagerResult<T>.Fail(503, "Pagamento indisponível no momento.");
        try
        {
            using var request = Request(method, path);
            if (body is not null) request.Content = JsonContent.Create(body, options: Json);
            using var response = await _http.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                _link.Success();
                var value = await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
                return value is null ? ManagerResult<T>.Fail(503, "Resposta vazia do painel.") : ManagerResult<T>.Ok(value);
            }

            var status = (int)response.StatusCode;
            ManagerError? error = null;
            try { error = await response.Content.ReadFromJsonAsync<ManagerError>(Json, cancellationToken); }
            catch (JsonException) { }
            if (status is 400 or 404) return ManagerResult<T>.Fail(status, error?.Title ?? "Não foi possível concluir.");

            _logger.LogWarning("Painel respondeu {Status} ao {Action} (empresa em {Path}): {Title}", status, action, path, error?.Title);
            return ManagerResult<T>.Fail(503, error?.Title is { Length: > 0 } t && status == 503 ? t : $"Não foi possível {action} agora. Tente de novo em instantes.");
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _link.Failure(ex.Message);
            _logger.LogWarning(ex, "Painel de gerenciamento indisponível ao {Action}.", action);
            return ManagerResult<T>.Fail(503, $"Não foi possível {action} agora. Tente de novo em instantes.");
        }
    }

    public async Task InvalidateAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        await _cache.RemoveAsync([AccessKey(businessId), LastKey(businessId), FeaturesKey(businessId)], cancellationToken);
        await _cache.BumpVersionsAsync(businessId, [CacheArea.Billing], cancellationToken);   // pagamentos/comprovantes
    }

    private HttpRequestMessage Request(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-Api-Key", _settings.ApiKey);
        return request;
    }

    private static BusinessAccess ToAccess(ManagerAccess a) =>
        new(a.HasSubscription, a.PlanCode, a.PlanName, a.Status, a.PlanDeleted, FromManager: true, Verified: true,
            a.BillingMode, a.Cycle, a.Price, a.NextBillingAt, a.GraceEndsAt, a.RenewalDue, a.Reason, a.ScheduledPlanName, a.ScheduledAt);

    private sealed record ManagerAccess(
        bool HasSubscription, string? PlanCode, string? PlanName, string? Status, bool PlanDeleted,
        string? BillingMode = null, string? Cycle = null, decimal? Price = null, DateTime? NextBillingAt = null,
        DateTime? GraceEndsAt = null, bool RenewalDue = false, string? Reason = null,
        string? ScheduledPlanName = null, DateTime? ScheduledAt = null);
    private sealed record ManagerError(string? Title);
}
