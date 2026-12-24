using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Controllers.Subscription;

/// <summary>
/// Plano atual. Pago pelo app (BillingMode Checkout): RenewalDue liga o aviso de renovação;
/// GraceEndsAt é até quando o acesso continua se o pagamento atrasar.
/// </summary>
public sealed record CurrentSubscriptionResponse(
    string? PlanCode, string? PlanName, string? Status, bool PlanDeleted,
    string? BillingMode = null, string? Cycle = null, decimal? Price = null, DateTime? NextBillingAt = null,
    DateTime? GraceEndsAt = null, bool RenewalDue = false, bool IsOwner = false,
    string? ScheduledPlanName = null, DateTime? ScheduledAt = null);
/// <param name="Expired">A assinatura paga venceu sem renovação (a tela explica e oferece pagar de novo).</param>
public sealed record SubscriptionPlansResponse(
    IReadOnlyList<AppPlan> Plans, AppContact? Specialist, bool IsOwner, bool HasSubscription, bool Expired = false, string? ExpiredPlanCode = null);
public sealed record SubscribeRequest(string PlanCode, string? Cycle);
public sealed record ConfirmPaymentRequest(string? Slug, string? TransactionNsu);

/// <summary>
/// Plano da empresa (vem do painel de gerenciamento por rota interna). Liberada sem assinatura:
/// é daqui que o dono escolhe o plano.
/// </summary>
[ApiController]
[Route("api/subscription")]
[Produces("application/json")]
[Authorize]
public class SubscriptionController : ControllerBase
{
    private static readonly TimeSpan CheckoutLock = TimeSpan.FromSeconds(10);

    private readonly ISubscriptionGate _subscriptions;
    private readonly IBusinessOwnership _ownership;
    private readonly ICacheService _cache;

    public SubscriptionController(ISubscriptionGate subscriptions, IBusinessOwnership ownership, ICacheService cache)
    {
        _subscriptions = subscriptions;
        _ownership     = ownership;
        _cache         = cache;
    }

    private Guid BusinessId => Guid.Parse(User.FindFirstValue("business_id")!);
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);

    /// <summary>Plano atual (tela inicial e guarda de rota do app). 204 = sem assinatura; 503 = não deu para confirmar.</summary>
    [HttpGet("current")]
    [ProducesResponseType(typeof(CurrentSubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Current(CancellationToken ct)
    {
        var access = await _subscriptions.GetAsync(BusinessId, ct);
        if (!access.Verified)
            return StatusCode(503, new { type = "subscription_unverified", title = "Não foi possível verificar sua assinatura. Tente de novo em instantes.", status = 503 });
        if (!access.HasSubscription) return NoContent();
        // Dono só importa para o aviso de renovação (quem paga)
        var isOwner = access.RenewalDue && await _ownership.IsOwnerAsync(UserId, BusinessId, ct);
        return Ok(ToResponse(access, isOwner));
    }

    /// <summary>Planos para escolher, contato do especialista (planos pagos) e se quem pede é o dono.</summary>
    [HttpGet("plans")]
    [ProducesResponseType(typeof(SubscriptionPlansResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Plans(CancellationToken ct)
    {
        var plans = await _subscriptions.ListPlansAsync(ct);
        if (plans is null)
            return StatusCode(503, new { type = "service_unavailable", title = "Não foi possível carregar os planos. Tente de novo.", status = 503 });
        var access = await _subscriptions.GetAsync(BusinessId, ct);
        var isOwner = await _ownership.IsOwnerAsync(UserId, BusinessId, ct);
        var expired = !access.HasSubscription && access.Reason == "expired";
        return Ok(new SubscriptionPlansResponse(plans.Plans, plans.Specialist, isOwner, access.HasSubscription, expired, expired ? access.PlanCode : null));
    }

    /// <summary>O dono assina um plano grátis. Plano pago: use POST checkout.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CurrentSubscriptionResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Subscribe([FromBody] SubscribeRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.PlanCode))
            return BadRequest(new { type = "domain_error", title = "Escolha um plano.", status = 400 });
        if (!await _ownership.IsOwnerAsync(UserId, BusinessId, ct))
            return StatusCode(403, new { type = "forbidden", title = "Só o responsável pela empresa pode escolher o plano.", status = 403 });

        var cycle = string.Equals(request.Cycle, "Yearly", StringComparison.OrdinalIgnoreCase) ? "Yearly" : "Monthly";
        var result = await _subscriptions.SubscribeAsync(BusinessId, request.PlanCode, cycle, ct);
        if (result.Error is not null)
            return StatusCode(result.Status, new { type = result.Status == 503 ? "service_unavailable" : "domain_error", title = result.Error, status = result.Status });

        var a = result.Access;
        return Ok(a is null ? new CurrentSubscriptionResponse(null, null, null, false) : ToResponse(a, true));
    }

    /// <summary>
    /// O dono escolheu um plano pago: devolve o link de pagamento (checkout do gateway). Pedir de
    /// novo devolve o mesmo link enquanto ele vale.
    /// </summary>
    [HttpPost("checkout")]
    [ProducesResponseType(typeof(CheckoutInfo), StatusCodes.Status200OK)]
    public async Task<IActionResult> Checkout([FromBody] SubscribeRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.PlanCode))
            return BadRequest(new { type = "domain_error", title = "Escolha um plano.", status = 400 });
        if (await OwnerOnlyAsync(ct) is { } forbidden) return forbidden;
        var cycle = string.Equals(request.Cycle, "Yearly", StringComparison.OrdinalIgnoreCase) ? "Yearly" : "Monthly";
        return await WithCheckoutLockAsync(() => _subscriptions.CheckoutAsync(BusinessId, request.PlanCode, cycle, ct), ct);
    }

    /// <summary>O dono paga a renovação (a partir de 7 dias antes do vencimento).</summary>
    [HttpPost("renewal")]
    [ProducesResponseType(typeof(CheckoutInfo), StatusCodes.Status200OK)]
    public async Task<IActionResult> Renewal(CancellationToken ct)
    {
        if (await OwnerOnlyAsync(ct) is { } forbidden) return forbidden;
        return await WithCheckoutLockAsync(() => _subscriptions.RenewalAsync(BusinessId, ct), ct);
    }

    /// <summary>
    /// Um pedido de link por vez por empresa (clique duplo). A trava sai ao terminar: um clique
    /// depois disso recebe o mesmo link pendente, que o manager reaproveita.
    /// </summary>
    private async Task<IActionResult> WithCheckoutLockAsync(Func<Task<ManagerResult<CheckoutInfo>>> action, CancellationToken ct)
    {
        var key = $"v1:biz:{BusinessId}:checkout-lock";
        if (!await _cache.TryAcquireAsync(key, CheckoutLock, ct))
            return Conflict(new { type = "in_progress", title = "Já estamos gerando o pagamento. Aguarde um instante.", status = 409 });
        try { return Result(await action()); }
        finally { await _cache.RemoveAsync([key], CancellationToken.None); }
    }

    /// <summary>
    /// Tela de retorno do checkout: confere o pagamento com os dados que o gateway mandou na URL
    /// e libera na hora se estiver pago. Qualquer pessoa da empresa pode (é só consulta).
    /// </summary>
    [HttpPost("charges/{chargeId:guid}/confirm")]
    [ProducesResponseType(typeof(ChargeInfo), StatusCodes.Status200OK)]
    public async Task<IActionResult> Confirm(Guid chargeId, [FromBody] ConfirmPaymentRequest request, CancellationToken ct) =>
        Result(await _subscriptions.ConfirmAsync(BusinessId, chargeId, request.Slug, request.TransactionNsu, ct));

    /// <summary>
    /// Plano pelo código (link de divulgação ou código promocional), público ou não. Aberto, sem
    /// login: o cadastro mostra o plano do link (o site já publica a mesma página do plano).
    /// </summary>
    [HttpGet("plans/{code}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AppPlanDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PlanByCode(string code, CancellationToken ct) =>
        Result(await _subscriptions.PlanByCodeAsync(code, ct));

    /// <summary>Pagamentos da empresa com o link do comprovante (só o dono).</summary>
    [HttpGet("charges")]
    [ProducesResponseType(typeof(ChargePage), StatusCodes.Status200OK)]
    public async Task<IActionResult> Charges([FromQuery] int page = 1, CancellationToken ct = default)
    {
        if (await OwnerOnlyAsync(ct, "Só o responsável pela empresa vê os pagamentos.") is { } forbidden) return forbidden;
        return Result(await _subscriptions.ListChargesAsync(BusinessId, page, ct));
    }

    /// <summary>Desfaz a troca agendada para o fim do ciclo (só o dono).</summary>
    [HttpDelete("scheduled")]
    [ProducesResponseType(typeof(CurrentSubscriptionResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelScheduled(CancellationToken ct)
    {
        if (await OwnerOnlyAsync(ct, "Só o responsável pela empresa pode trocar o plano.") is { } forbidden) return forbidden;
        var result = await _subscriptions.CancelScheduledAsync(BusinessId, ct);
        return result.Value is null ? Result(result) : Ok(ToResponse(result.Value, true));
    }

    [HttpGet("charges/{chargeId:guid}")]
    [ProducesResponseType(typeof(ChargeInfo), StatusCodes.Status200OK)]
    public async Task<IActionResult> Charge(Guid chargeId, CancellationToken ct) =>
        Result(await _subscriptions.GetChargeAsync(BusinessId, chargeId, ct));

    private async Task<IActionResult?> OwnerOnlyAsync(CancellationToken ct, string message = "Só o responsável pela empresa pode pagar o plano.") =>
        await _ownership.IsOwnerAsync(UserId, BusinessId, ct)
            ? null
            : StatusCode(403, new { type = "forbidden", title = message, status = 403 });

    private IActionResult Result<T>(ManagerResult<T> result) where T : class =>
        result.Value is not null
            ? Ok(result.Value)
            : StatusCode(result.Status, new
            {
                type = result.Status switch { 404 => "not_found", 503 => "service_unavailable", _ => "domain_error" },
                title = result.Error, status = result.Status,
            });

    private static CurrentSubscriptionResponse ToResponse(BusinessAccess a, bool isOwner) => new(
        a.PlanCode, a.PlanName, a.Status, a.PlanDeleted, a.BillingMode, a.Cycle, a.Price, a.NextBillingAt, a.GraceEndsAt, a.RenewalDue, isOwner,
        a.ScheduledPlanName, a.ScheduledAt);
}
