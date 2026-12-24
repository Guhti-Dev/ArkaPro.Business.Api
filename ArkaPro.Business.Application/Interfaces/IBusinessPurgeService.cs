namespace ArkaPro.Business.Application.Interfaces;

/// <summary>
/// Exclusão DEFINITIVA de uma empresa e de tudo o que é dela (painel de gerenciamento:
/// limpar contas de teste). Não há volta. Pessoas, endereços, contatos e documentos
/// usados também por outra empresa são preservados.
/// </summary>
public interface IBusinessPurgeService
{
    /// <summary>O que seria apagado (mesmo escopo da exclusão, sem apagar nada).</summary>
    Task<BusinessPurgeReport?> PreviewAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Apaga tudo numa transação (ou tudo, ou nada) e depois os arquivos do storage.</summary>
    Task<BusinessPurgeReport?> PurgeAsync(Guid businessId, CancellationToken cancellationToken = default);
}

/// <param name="Steps">Na ordem em que são apagados (dependentes primeiro).</param>
/// <param name="FileKeys">Arquivos fora da pasta da empresa (formatos antigos) apagados um a um.</param>
/// <param name="FilesDeleted">Arquivos apagados no storage (nulo na prévia).</param>
public sealed record BusinessPurgeReport(
    Guid BusinessId,
    string BusinessName,
    IReadOnlyList<BusinessPurgeStep> Steps,
    int TotalRows,
    string StoragePrefix,
    IReadOnlyList<string> FileKeys,
    int? FilesDeleted,
    IReadOnlyList<string> Warnings);

public sealed record BusinessPurgeStep(string Table, string Label, int Rows);
