namespace ArkaPro.Business.Application.Interfaces;

/// <summary>
/// Cliente da arkapro-notification-api: todo e-mail sai por ela (templates, fila com
/// reenvio automático e histórico ficam lá). Aqui só se escolhe o template e se
/// mandam os dados — ver <see cref="NotificationTemplates"/>.
/// </summary>
public interface INotificationClient
{
    /// <exception cref="NotificationException">Pedido recusado ou serviço indisponível.</exception>
    Task<NotificationSendResult> SendEmailAsync(NotificationEmailRequest request, CancellationToken cancellationToken = default);

    // ── Notificações no app (o sino) ───────────────────────────────────────

    /// <summary>Cria a notificação para cada usuário (a mesma IdempotencyKey não repete para o mesmo usuário).</summary>
    Task<int> SendInAppAsync(InAppNotificationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Não lidas + as mais recentes do usuário (com cache no Redis, lá na notification-api).</summary>
    Task<InboxSummaryDto> GetInboxSummaryAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<InboxPageDto> ListInboxAsync(Guid userId, bool unreadOnly, int? page, int? pageSize, CancellationToken cancellationToken = default);

    /// <exception cref="Domain.Exceptions.NotFoundException">Não existe ou é de outro usuário.</exception>
    Task MarkReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default);

    Task<int> MarkAllReadAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <param name="Recipients">Ids dos usuários que recebem.</param>
/// <param name="IdempotencyKey">Ex.: "budget-approved:{budgetId}" — aprovar de novo não repete o aviso.</param>
public record InAppNotificationRequest(
    string Template,
    IReadOnlyList<Guid> Recipients,
    Guid? BusinessId,
    object Data,
    string? Reference = null,
    string? IdempotencyKey = null);

public record InAppNotificationDto(
    Guid Id, string Template, string Title, string Message, string? Link, string? Reference,
    bool Read, DateTime CreatedAt, DateTime? ReadAt);

public record InboxSummaryDto(int UnreadCount, IReadOnlyList<InAppNotificationDto> Items)
{
    public static InboxSummaryDto Empty { get; } = new(0, []);
}

public record InboxPageDto(IReadOnlyList<InAppNotificationDto> Items, int Total, int Page, int PageSize);

/// <param name="Data">Dados do template (serializados em camelCase).</param>
/// <param name="Reference">Para consultar o histórico depois (ex.: id do orçamento).</param>
/// <param name="WaitForDelivery">
/// true: a notification faz a primeira tentativa na hora e devolve o resultado.
/// false: só enfileira (resposta imediata).
/// </param>
public record NotificationEmailRequest(
    string Template,
    string To,
    string? ToName,
    object Data,
    IReadOnlyList<NotificationAttachment>? Attachments = null,
    string? Reference = null,
    bool WaitForDelivery = false);

/// <param name="ContentBase64">Conteúdo em base64 (sem o prefixo data:).</param>
public record NotificationAttachment(string FileName, string ContentBase64, string? ContentType = null);

/// <param name="Status">Sent, Pending (na fila — vai tentar de novo), Failed ou Skipped (serviço não configurado).</param>
public record NotificationSendResult(Guid? Id, string Status, string? Error)
{
    public static NotificationSendResult Skipped { get; } = new(null, "Skipped", null);

    public bool IsFailed => Status == "Failed";
    public bool IsQueued => Status == "Pending";
}

/// <summary>Falha ao pedir o envio. <see cref="Rejected"/> = a notification recusou os dados (ex.: e-mail inválido).</summary>
public class NotificationException : Exception
{
    public bool Rejected { get; }

    public NotificationException(string message, bool rejected, Exception? inner = null) : base(message, inner)
        => Rejected = rejected;
}

/// <summary>Templates da notification-api e o contrato de dados de cada um.</summary>
public static class NotificationTemplates
{
    /// <summary>Código de acesso do orçamento (link de aprovação protegido).</summary>
    public const string BudgetSecureCode = "budget-secure-code";

    /// <summary>Orçamento em PDF (exige anexo).</summary>
    public const string BudgetShare = "budget-share";

    /// <summary>No app: o cliente aprovou o orçamento pelo link.</summary>
    public const string BudgetApproved = "budget-approved";

    /// <summary>No app: o cliente recusou o orçamento pelo link.</summary>
    public const string BudgetRejected = "budget-rejected";
}

public record BudgetSecureCodeEmailData(
    string ClientName, string BusinessName, string BudgetNumber, decimal BudgetTotal,
    DateTime ValidUntil, string SecureCode, string ApprovalUrl);

public record BudgetShareEmailData(
    string ClientName, string BusinessName, string BudgetNumber, decimal BudgetTotal,
    DateTime ValidUntil, string ApprovalUrl, bool RequiresSecureCode, string? CustomMessage);

/// <summary>Dados dos avisos "budget-approved" e "budget-rejected".</summary>
public record BudgetResponseData(Guid BudgetId, string BudgetNumber, string? ClientName, decimal Total);
