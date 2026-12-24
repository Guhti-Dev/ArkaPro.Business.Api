namespace ArkaPro.Business.Domain.Entity.Business;

/// <summary>
/// Onboarding da empresa (1:1 com EMPRESA). Hoje é só o modal de boas-vindas; o processo de
/// onboarding vai crescer aqui. <see cref="Enabled"/> é decidido no cadastro pelo recurso
/// "app.onboarding" do painel de gestão e não muda depois.
/// </summary>
public class BusinessOnboarding
{
    public Guid BusinessId { get; private set; }
    public bool Enabled { get; private set; } = true;
    /// <summary>Quando o responsável fechou o modal de boas-vindas (null = ainda não viu).</summary>
    public DateTime? WelcomeSeenAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private BusinessOnboarding() { }

    public static BusinessOnboarding Create(Guid businessId, bool enabled) =>
        new() { BusinessId = businessId, Enabled = enabled, CreatedAt = DateTime.UtcNow };

    public bool ShouldShowWelcome => Enabled && WelcomeSeenAt is null;

    public void MarkWelcomeSeen() => WelcomeSeenAt ??= DateTime.UtcNow;
}
