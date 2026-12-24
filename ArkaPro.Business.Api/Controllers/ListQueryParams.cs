using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Domain.Common;

namespace ArkaPro.Business.Api.Controllers;

/// <summary>
/// Parâmetros comuns das listagens (query string):
/// <c>?search=texto&amp;from=2026-10-01T00:00:00-03:00&amp;to=2026-11-01T00:00:00-03:00&amp;page=1&amp;pageSize=20</c>.
/// Sem <c>page</c>, a listagem devolve todos os registros.
/// </summary>
public class ListQueryParams
{
    /// <summary>Texto livre (nome, telefone, número do orçamento — depende da listagem).</summary>
    [FromQuery(Name = "search")] public string? Search { get; set; }

    /// <summary>Início do período (inclusivo), com fuso. Ex.: 2026-10-01T00:00:00-03:00.</summary>
    [FromQuery(Name = "from")] public DateTimeOffset? From { get; set; }

    /// <summary>Fim do período (exclusivo), com fuso. Para incluir o dia 31, envie o dia 1º seguinte.</summary>
    [FromQuery(Name = "to")] public DateTimeOffset? To { get; set; }

    /// <summary>Página (começa em 1). Ausente = sem paginação.</summary>
    [FromQuery(Name = "page")] public int? Page { get; set; }

    /// <summary>Itens por página (1 a 100, padrão 20).</summary>
    [FromQuery(Name = "pageSize")] public int? PageSize { get; set; }

    public ListFilter ToFilter() => new(
        Search: string.IsNullOrWhiteSpace(Search) ? null : Search.Trim(),
        From: From?.UtcDateTime,
        To: To?.UtcDateTime,
        Page: Page,
        PageSize: PageSize ?? ListFilter.DefaultPageSize);
}
