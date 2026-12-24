using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Api.Security;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Controllers.Internal;

/// <summary>
/// Ações administrativas do painel de gerenciamento (rede interna + chave). Não aparecem no Swagger.
/// </summary>
[ApiController]
[Route("internal/admin")]
[InternalApiKey]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalAdminController : ControllerBase
{
    private readonly IBusinessPurgeService _purge;
    private readonly ISubscriptionGate _subscriptions;

    public InternalAdminController(IBusinessPurgeService purge, ISubscriptionGate subscriptions)
    {
        _purge         = purge;
        _subscriptions = subscriptions;
    }

    /// <summary>
    /// A assinatura da empresa mudou no painel: esquece o que está em cache (assinatura e recursos),
    /// para liberar ou bloquear o uso já na próxima ação.
    /// </summary>
    [HttpDelete("businesses/{businessId:guid}/access-cache")]
    public async Task<IActionResult> InvalidateAccess(Guid businessId, CancellationToken ct)
    {
        await _subscriptions.InvalidateAsync(businessId, ct);
        return NoContent();
    }

    /// <summary>O que a exclusão da empresa apagaria (nada é alterado).</summary>
    [HttpGet("businesses/{businessId:guid}/purge-preview")]
    public async Task<IActionResult> PurgePreview(Guid businessId, CancellationToken ct)
    {
        var report = await _purge.PreviewAsync(businessId, ct);
        return report is null ? NotFound(new { type = "not_found", title = "Empresa não encontrada.", status = 404 }) : Ok(report);
    }

    /// <summary>
    /// Exclui DEFINITIVAMENTE a empresa e tudo o que é dela. Exige ?confirm={businessId}
    /// (proteção contra chamada acidental; a confirmação pelo nome fica no painel).
    /// </summary>
    [HttpDelete("businesses/{businessId:guid}")]
    public async Task<IActionResult> Purge(Guid businessId, [FromQuery] Guid confirm, CancellationToken ct)
    {
        if (confirm != businessId)
            return BadRequest(new { type = "domain_error", title = "Confirmação inválida.", status = 400 });
        var report = await _purge.PurgeAsync(businessId, ct);
        return report is null ? NotFound(new { type = "not_found", title = "Empresa não encontrada.", status = 404 }) : Ok(report);
    }
}
