namespace ArkaPro.Business.Application.Caching;

/// <summary>
/// Tempo de vida de cada leitura em cache. A invalidação nas escritas é o que
/// mantém o dado certo; o TTL é a rede de segurança se alguma invalidação falhar.
/// </summary>
public static class CacheTtl
{
    public static readonly TimeSpan Static        = TimeSpan.FromHours(24);    // unidades de medida
    public static readonly TimeSpan Reference     = TimeSpan.FromMinutes(30);  // configurações, perfil, catálogo, divisões
    public static readonly TimeSpan BudgetDetail  = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan BudgetList    = TimeSpan.FromMinutes(5);   // lista e painel
    public static readonly TimeSpan Reports       = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan Distance      = TimeSpan.FromDays(30);     // Google Maps (chamada paga)
    public static readonly TimeSpan Ownership     = TimeSpan.FromDays(7);      // unidade → empresa (nunca muda)
    public static readonly TimeSpan Session       = TimeSpan.FromMinutes(30);  // entrada no app (login, reabrir)
    public static readonly TimeSpan Owner         = TimeSpan.FromHours(24);    // responsável pela empresa
}
