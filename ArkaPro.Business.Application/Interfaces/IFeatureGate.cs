namespace ArkaPro.Business.Application.Interfaces;

/// <summary>
/// Recursos liga/desliga controlados pelo painel de gerenciamento (arkapro-manager-api):
/// chave geral, plano da assinatura e exceções por cliente. Fail-open: com o painel fora
/// ou não configurado, tudo fica liberado (o cliente nunca é travado por falha nossa).
/// </summary>
public interface IFeatureGate
{
    Task<bool> IsEnabledAsync(Guid businessId, string featureKey, CancellationToken cancellationToken = default);

    /// <summary>Chaves ligadas para a empresa (para o app esconder o que não está disponível).</summary>
    Task<IReadOnlyList<string>> GetEnabledAsync(Guid businessId, CancellationToken cancellationToken = default);
}

/// <summary>Chaves dos recursos usados aqui (cadastradas no painel com o mesmo nome).</summary>
public static class FeatureKeys
{
    /// <summary>Orçamento com IA a partir da planta.</summary>
    public const string AiBudgetAnalysis = "ai.budget-analysis";

    /// <summary>Onboarding (boas-vindas) de quem acaba de criar a conta. Consultado só no cadastro.</summary>
    public const string Onboarding = "app.onboarding";

    /// <summary>Gráfico "Orçamentos do mês" no dashboard do app (só exibição; o app esconde quando desligado).</summary>
    public const string DashboardChart = "app.dashboard-chart";

    /// <summary>Todos os conhecidos — o que fica liberado quando o painel não responde.</summary>
    public static readonly IReadOnlyList<string> All = [AiBudgetAnalysis, Onboarding, DashboardChart];
}
