namespace ArkaPro.Business.Domain.Common;

/// <summary>
/// Filtro comum das listagens: busca textual, período (por data de criação) e paginação.
/// Sem <see cref="Page"/>, a listagem devolve todos os registros (compatível com
/// quem precisa da lista completa, como os seletores do orçamento).
/// </summary>
/// <param name="Search">Texto livre; cada listagem decide em quais campos procurar.</param>
/// <param name="From">Início do período (inclusivo), em UTC.</param>
/// <param name="To">Fim do período (exclusivo), em UTC.</param>
/// <param name="Page">Página (começa em 1). Nulo = sem paginação.</param>
/// <param name="PageSize">Itens por página (1 a 100).</param>
public record ListFilter(
    string? Search = null,
    DateTime? From = null,
    DateTime? To = null,
    int? Page = null,
    int PageSize = ListFilter.DefaultPageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static readonly ListFilter None = new();

    /// <summary>Caractere de escape usado em <see cref="SearchPattern"/> (passe-o ao ILIKE).</summary>
    public const string LikeEscape = "\\";

    public bool HasSearch => !string.IsNullOrWhiteSpace(Search);

    /// <summary>Padrão para ILIKE com os curingas do usuário escapados.</summary>
    public string SearchPattern
    {
        get
        {
            var term = (Search ?? string.Empty).Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
            return $"%{term}%";
        }
    }

    public bool IsPaged => Page.HasValue;
    public int SafePage => Math.Max(1, Page ?? 1);
    public int SafePageSize => Math.Clamp(PageSize, 1, MaxPageSize);
    public int Skip => (SafePage - 1) * SafePageSize;
}

/// <summary>Página de resultados + total de registros que atendem ao filtro.</summary>
public record PagedList<T>(List<T> Items, int TotalCount);
