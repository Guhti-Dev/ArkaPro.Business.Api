namespace ArkaPro.Business.Application.Interfaces;

/// <summary>
/// Assinatura da empresa no painel de gerenciamento (arkapro-manager-api, só por rota interna).
/// Toda empresa precisa de uma assinatura em vigor (nem que seja a do plano grátis) para usar o app.
/// Painel fora: vale a última resposta boa (24 h); sem ela, o uso fica BLOQUEADO até conseguir confirmar.
/// </summary>
public interface ISubscriptionGate
{
    /// <summary>
    /// Assinatura em vigor (em cache). Bloquear quando <see cref="BusinessAccess.Verified"/> for falso
    /// (não deu para confirmar) ou <see cref="BusinessAccess.HasSubscription"/> for falso.
    /// </summary>
    Task<BusinessAccess> GetAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Planos para a tela de escolha e o contato do especialista (em cache).</summary>
    Task<AppPlans?> ListPlansAsync(CancellationToken cancellationToken = default);

    /// <summary>Assina um plano grátis. Erro do painel (plano pago, já assinado…) vem em <see cref="SubscribeResult.Error"/>.</summary>
    Task<SubscribeResult> SubscribeAsync(Guid businessId, string planCode, string cycle, CancellationToken cancellationToken = default);

    /// <summary>Link de pagamento de um plano pago (o preço vem do painel; o app só diz qual plano).</summary>
    Task<ManagerResult<CheckoutInfo>> CheckoutAsync(Guid businessId, string planCode, string cycle, CancellationToken cancellationToken = default);

    /// <summary>Link de pagamento da renovação (a partir de 7 dias antes do vencimento).</summary>
    Task<ManagerResult<CheckoutInfo>> RenewalAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>O pagador voltou do checkout: confere e, se pago, libera na hora (limpa o cache da empresa).</summary>
    Task<ManagerResult<ChargeInfo>> ConfirmAsync(Guid businessId, Guid chargeId, string? slug, string? transactionNsu, CancellationToken cancellationToken = default);

    /// <summary>Situação da cobrança (tela de retorno). Paga: limpa o cache da empresa.</summary>
    Task<ManagerResult<ChargeInfo>> GetChargeAsync(Guid businessId, Guid chargeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Plano pelo código (link de divulgação ou código promocional), público ou não. Em cache;
    /// código inexistente → Status 404.
    /// </summary>
    Task<ManagerResult<AppPlanDetail>> PlanByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>Pagamentos da empresa com o link do comprovante (em cache curto; limpo quando um pagamento entra).</summary>
    Task<ManagerResult<ChargePage>> ListChargesAsync(Guid businessId, int page, CancellationToken cancellationToken = default);

    /// <summary>Desfaz a troca agendada para o fim do ciclo (limpa o cache da empresa).</summary>
    Task<ManagerResult<BusinessAccess>> CancelScheduledAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Esquece o que está em cache da empresa (assinatura, recursos e pagamentos).</summary>
    Task InvalidateAsync(Guid businessId, CancellationToken cancellationToken = default);
}

/// <summary>Resposta do painel: Value quando deu certo; senão Status (400, 404, 503) e a mensagem para o usuário.</summary>
public sealed record ManagerResult<T>(T? Value, int Status, string? Error) where T : class
{
    public static ManagerResult<T> Ok(T value) => new(value, 200, null);
    public static ManagerResult<T> Fail(int status, string error) => new(null, status, error);
}

/// <summary>Link para pagar. ChargeId volta na URL de retorno (?charge=...).</summary>
public sealed record CheckoutInfo(Guid ChargeId, string CheckoutUrl, DateTime ExpiresAt, decimal Amount, string PlanName, string Cycle, string Kind);

/// <summary>Situação da cobrança: Pending, Paid, Expired ou Failed.</summary>
public sealed record ChargeInfo(Guid ChargeId, string Status, string Kind, string PlanName, decimal Amount, DateTime? PaidAt, string? ReceiptUrl)
{
    public bool IsPaid => Status == "Paid";
}

/// <param name="FromManager">Resposta nova do painel (vai para o cache). Falso = cópia antiga ou contingência.</param>
/// <param name="Verified">Falso = não deu para confirmar (painel fora e sem cópia): bloquear.</param>
/// <param name="BillingMode">Manual (painel) ou Checkout (pago pelo app: vence se não renovar).</param>
/// <param name="RenewalDue">Hora de avisar e liberar o pagamento da renovação (7 dias antes, ou atrasada).</param>
/// <param name="GraceEndsAt">Atrasada: o acesso vai até aqui. Depois, HasSubscription=false com Reason "expired".</param>
public sealed record BusinessAccess(
    bool HasSubscription, string? PlanCode, string? PlanName, string? Status, bool PlanDeleted, bool FromManager, bool Verified = true,
    string? BillingMode = null, string? Cycle = null, decimal? Price = null, DateTime? NextBillingAt = null, DateTime? GraceEndsAt = null,
    bool RenewalDue = false, string? Reason = null, string? ScheduledPlanName = null, DateTime? ScheduledAt = null);

/// <summary>Como está a conversa com o painel (para o /health/details).</summary>
public interface IManagerLinkStatus
{
    bool Configured { get; }
    DateTime? LastSuccessAt { get; }
    DateTime? LastFailureAt { get; }
    string? LastError { get; }
    void Success();
    void Failure(string error);
}

public sealed record AppPlan(
    string Code, string Name, string? Description, string? Tagline, decimal MonthlyPrice, decimal YearlyPrice,
    decimal YearlyMonthlyPrice, bool IsHighlighted, string? ButtonText, IReadOnlyList<string> Items);

/// <summary>Plano com limites (consulta pelo código).</summary>
public sealed record AppPlanDetail(AppPlan Plan, int TrialDays, bool IsPublic, int? MaxUsers, int? MaxBudgetsPerMonth);

/// <summary>Um pagamento da empresa. Kind: New, Renewal ou Change. Status: Pending ou Paid.</summary>
public sealed record ChargeRow(
    Guid ChargeId, string Kind, string PlanName, string Cycle, decimal Amount, string Status, DateTime CreatedAt, DateTime? PaidAt,
    DateTime ExpiresAt, string? ReceiptUrl, string? CaptureMethod, int? Installments);

public sealed record ChargePage(IReadOnlyList<ChargeRow> Items, int Page, int PageSize, int Total);

public sealed record AppContact(string Key, string Phone, string Message);

public sealed record AppPlans(IReadOnlyList<AppPlan> Plans, AppContact? Specialist);

public sealed record SubscribeResult(BusinessAccess? Access, int Status, string? Error);

/// <summary>Quem pode escolher o plano da empresa (o dono).</summary>
public interface IBusinessOwnership
{
    Task<bool> IsOwnerAsync(Guid userId, Guid businessId, CancellationToken cancellationToken = default);
}
