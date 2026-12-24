using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Domain.Exceptions;
using ArkaPro.Business.Infrastructure.Settings;

namespace ArkaPro.Business.Infrastructure.Notifications;

/// <summary>
/// Implementação de <see cref="INotificationClient"/> via HTTP (X-Api-Key).
/// A notification-api só é acessível pela rede interna do Docker.
/// </summary>
public class NotificationApiClient : INotificationClient
{
    public const string Origin = "arkapro-api";

    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    private readonly HttpClient _http;
    private readonly NotificationSettings _settings;
    private readonly ILogger<NotificationApiClient> _logger;

    public NotificationApiClient(HttpClient http, IOptions<NotificationSettings> settings, ILogger<NotificationApiClient> logger)
    {
        _http     = http;
        _settings = settings.Value;
        _logger   = logger;
    }

    private bool Configured => !string.IsNullOrWhiteSpace(_settings.BaseUrl);

    // ── E-mail ──────────────────────────────────────────────────────────────

    public async Task<NotificationSendResult> SendEmailAsync(NotificationEmailRequest request, CancellationToken cancellationToken = default)
    {
        if (!Configured)
        {
            _logger.LogWarning("Notification:BaseUrl não configurada — e-mail '{Template}' para {To} não enviado.", request.Template, request.To);
            return NotificationSendResult.Skipped;
        }

        var body = new
        {
            template        = request.Template,
            to              = request.To,
            toName          = request.ToName,
            data            = request.Data,
            attachments     = request.Attachments,
            origin          = Origin,
            reference       = request.Reference,
            waitForDelivery = request.WaitForDelivery,
        };

        var what = $"e-mail '{request.Template}' para {request.To}";
        using var response = await SendAsync(HttpMethod.Post, "api/notifications/email", body, what, cancellationToken);

        var result = await response.Content.ReadFromJsonAsync<SendResponse>(Json, cancellationToken);
        if (result?.Status == "Failed")
            _logger.LogWarning("E-mail '{Template}' para {To} recusado pelo provedor (notificação {Id}): {Error}",
                request.Template, request.To, result.Id, result.Error);
        return new NotificationSendResult(result?.Id, result?.Status ?? "Pending", result?.Error);
    }

    // ── Notificações no app ─────────────────────────────────────────────────

    public async Task<int> SendInAppAsync(InAppNotificationRequest request, CancellationToken cancellationToken = default)
    {
        if (!Configured)
        {
            _logger.LogWarning("Notification:BaseUrl não configurada — notificação '{Template}' não criada.", request.Template);
            return 0;
        }

        var body = new
        {
            template       = request.Template,
            recipients     = request.Recipients,
            businessId     = request.BusinessId,
            data           = request.Data,
            origin         = Origin,
            reference      = request.Reference,
            idempotencyKey = request.IdempotencyKey,
        };

        using var response = await SendAsync(HttpMethod.Post, "api/notifications/in-app", body,
            $"notificação '{request.Template}'", cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<InAppSendResponse>(Json, cancellationToken);
        return result?.Created ?? 0;
    }

    public async Task<InboxSummaryDto> GetInboxSummaryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (!Configured) return InboxSummaryDto.Empty;
        using var response = await SendAsync(HttpMethod.Get, $"api/notifications/in-app/summary?recipientId={userId}", null,
            "caixa de notificações", cancellationToken);
        return await response.Content.ReadFromJsonAsync<InboxSummaryDto>(Json, cancellationToken) ?? InboxSummaryDto.Empty;
    }

    public async Task<InboxPageDto> ListInboxAsync(Guid userId, bool unreadOnly, int? page, int? pageSize, CancellationToken cancellationToken = default)
    {
        if (!Configured) return new InboxPageDto([], 0, page ?? 1, pageSize ?? 20);
        var query = $"recipientId={userId}&unreadOnly={(unreadOnly ? "true" : "false")}"
                  + (page is null ? "" : $"&page={page}") + (pageSize is null ? "" : $"&pageSize={pageSize}");
        using var response = await SendAsync(HttpMethod.Get, $"api/notifications/in-app?{query}", null,
            "lista de notificações", cancellationToken);
        return await response.Content.ReadFromJsonAsync<InboxPageDto>(Json, cancellationToken)
            ?? new InboxPageDto([], 0, page ?? 1, pageSize ?? 20);
    }

    public async Task MarkReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (!Configured) return;
        using var _ = await SendAsync(HttpMethod.Post, $"api/notifications/in-app/{notificationId}/read?recipientId={userId}", null,
            "marcar notificação como lida", cancellationToken);
    }

    public async Task<int> MarkAllReadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (!Configured) return 0;
        using var response = await SendAsync(HttpMethod.Post, $"api/notifications/in-app/read-all?recipientId={userId}", null,
            "marcar todas como lidas", cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<ReadAllResponse>(Json, cancellationToken);
        return result?.Updated ?? 0;
    }

    // ── HTTP comum ──────────────────────────────────────────────────────────

    /// <summary>
    /// Faz a chamada e traduz as falhas: 400 → <see cref="NotificationException"/> (recusado),
    /// 404 → <see cref="NotFoundException"/>, rede/timeout/outros → <see cref="NotificationException"/>.
    /// </summary>
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, string what, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(method, path);
        if (body is not null) message.Content = JsonContent.Create(body, options: Json);
        message.Headers.Add("X-Api-Key", _settings.ApiKey);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(message, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Notification-api indisponível — {What}.", what);
            throw new NotificationException("Serviço de notificações indisponível.", rejected: false, ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Notification-api não respondeu a tempo — {What}.", what);
            throw new NotificationException("Serviço de notificações não respondeu a tempo.", rejected: false, ex);
        }

        if (response.IsSuccessStatusCode) return response;

        using (response)
        {
            switch (response.StatusCode)
            {
                case HttpStatusCode.BadRequest:
                    var problem = await ReadProblemAsync(response, cancellationToken);
                    _logger.LogWarning("Notification-api recusou {What}: {Problem}", what, problem);
                    throw new NotificationException(problem, rejected: true);
                case HttpStatusCode.NotFound:
                    throw new NotFoundException("Notificação não encontrada.");
                default:
                    // 401 aqui = Notification:ApiKey diferente do Auth:ApiKey de lá
                    _logger.LogError("Notification-api retornou {Status} — {What}.", (int)response.StatusCode, what);
                    throw new NotificationException($"Serviço de notificações retornou {(int)response.StatusCode}.", rejected: false);
            }
        }
    }

    /// <summary>Primeira mensagem de validação (ex.: "E-mail do destinatário inválido.") ou o título do erro.</summary>
    private static async Task<string> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>(Json, cancellationToken);
            return problem?.Errors?.Values.SelectMany(v => v).FirstOrDefault()
                ?? problem?.Title
                ?? "Pedido recusado pelo serviço de notificações.";
        }
        catch (JsonException)
        {
            return "Pedido recusado pelo serviço de notificações.";
        }
    }

    private record SendResponse(Guid Id, string Status, string? Error);

    private record InAppSendResponse(int Created, int Skipped);

    private record ReadAllResponse(int Updated);

    private record Problem(string? Title, Dictionary<string, string[]>? Errors);
}
