namespace ArkaPro.Business.Application.Interfaces;

/// <summary>Falha ao falar com outro serviço do domínio (fora do ar, timeout, resposta inesperada).</summary>
public sealed class PeerServiceException(string service, string message, Exception? inner = null)
    : Exception($"{service}: {message}", inner)
{
    public string Service { get; } = service;
}

/// <summary>Uma tabela apagada (ou contada, na prévia) por um serviço.</summary>
public sealed record PeerPurgeStep(string Table, string Label, int Rows);

/// <summary>Resultado da exclusão de empresa num serviço: linhas por tabela e arquivos que ficaram para apagar.</summary>
public sealed record PeerPurgeResult(List<PeerPurgeStep> Steps, List<string> FileKeys);

/// <summary>Pedido de exclusão: o Business monta o escopo (unidades e usuários exclusivos da empresa).</summary>
public sealed record PeerPurgeRequest(Guid BusinessId, List<Guid> OperationalUnitIds, List<Guid> UserIds, bool Execute);

/// <summary>ArkaPro.Customer.Api: pessoas, usuários e clientes.</summary>
public interface ICustomerService
{
    /// <summary>Documento já cadastrado para alguma pessoa?</summary>
    Task<bool> DocumentExistsAsync(string number, CancellationToken cancellationToken = default);
    Task<PeerPurgeResult> PurgeAsync(PeerPurgeRequest request, CancellationToken cancellationToken = default);
}

/// <summary>ArkaPro.Order.Api: orçamentos, catálogo e configurações do orçamento.</summary>
public interface IOrderService
{
    Task<PeerPurgeResult> PurgeAsync(PeerPurgeRequest request, CancellationToken cancellationToken = default);
}
