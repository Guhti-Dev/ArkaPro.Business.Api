using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Controllers.Notifications;

/// <summary>
/// Notificações do usuário logado (o sino do app). Repassa para a arkapro-notification-api,
/// que guarda as notificações e mantém o resumo de cada usuário em cache (Redis).
/// </summary>
[ApiController]
[Route("api/notifications")]
[Produces("application/json")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationClient _notifications;

    public NotificationsController(INotificationClient notifications) => _notifications = notifications;

    // O "sub" do JWT chega mapeado para NameIdentifier (MapInboundClaims padrão).
    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    /// <summary>Não lidas + as 10 mais recentes. O app consulta a cada 30 s.</summary>
    /// <response code="503">Serviço de notificações fora do ar</response>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(InboxSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
        => Ok(await _notifications.GetInboxSummaryAsync(CurrentUserId, cancellationToken));

    /// <summary>Lista paginada, da mais recente para a mais antiga.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(InboxPageDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] bool unreadOnly, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
        => Ok(await _notifications.ListInboxAsync(CurrentUserId, unreadOnly, page, pageSize, cancellationToken));

    /// <summary>Marca uma notificação como lida.</summary>
    /// <response code="404">Não existe ou é de outro usuário</response>
    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await _notifications.MarkReadAsync(id, CurrentUserId, cancellationToken);
        return NoContent();
    }

    /// <summary>Marca todas como lidas.</summary>
    [HttpPatch("read-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
        => Ok(new { updated = await _notifications.MarkAllReadAsync(CurrentUserId, cancellationToken) });
}
