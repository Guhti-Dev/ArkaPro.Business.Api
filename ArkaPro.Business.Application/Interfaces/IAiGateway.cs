using System.Text.Json;

namespace ArkaPro.Business.Application.Interfaces;

/// <summary><see cref="ReusedId"/> preenchido = o mesmo pedido já foi analisado (não envia de novo).</summary>
public sealed record AiCheckResult(Guid? ReusedId, string? Status);

public sealed record AiAnalysisFile(string StorageKey, string FileName, string ContentType, long SizeBytes);

public sealed record AiCreateAnalysis(
    Guid Id, Guid BusinessId, Guid OperationalUnitId, Guid? UserId, string Instruction, string CacheKey,
    List<AiAnalysisFile> Files);

public sealed record AiCreateResult(Guid Id, string Status, bool Reused);

public sealed record AiAnalysisFileRef(string FileName, string ContentType, string StorageKey);

/// <summary>Análise como a API de IA devolve. <see cref="Result"/> = sugestão (JSON) quando concluída.</summary>
public sealed record AiAnalysis(
    Guid Id, string Status, string Instruction, string? Error, JsonElement? Result,
    List<AiAnalysisFileRef> Files, DateTime CreatedAt);

public sealed record AiPurgedTable(string Table, string Label, int Rows);

public sealed record AiPurgeResult(List<AiPurgedTable> Tables, int TotalRows);

/// <summary>
/// arkapro-ia-api (rede interna): dona das análises e do consumo de IA, no banco ARKAPRO_IA.
/// Os arquivos continuam no R2 deste backend; a IA os busca pela rota interna
/// <c>api/internal/ai/files</c>.
/// Regra de negócio recusada (instrução, limite do mês) → <c>DomainException</c>;
/// análise de outra empresa ou inexistente → <c>NotFoundException</c>;
/// IA fora do ar → <see cref="AiServiceException"/> (503).
/// </summary>
public interface IAiGateway
{
    Task<AiCheckResult> CheckBudgetAnalysisAsync(Guid businessId, string cacheKey, string instruction, CancellationToken cancellationToken = default);

    Task<AiCreateResult> CreateBudgetAnalysisAsync(AiCreateAnalysis request, CancellationToken cancellationToken = default);

    Task<AiAnalysis> GetBudgetAnalysisAsync(Guid id, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Apaga (ou só conta) análises e consumo da empresa na IA.</summary>
    Task<AiPurgeResult> PurgeBusinessAsync(Guid businessId, bool execute, CancellationToken cancellationToken = default);
}

/// <summary>A API de IA não respondeu ou não está configurada (vira 503).</summary>
public class AiServiceException : Exception
{
    public AiServiceException(string message, Exception? inner = null) : base(message, inner) { }
}
