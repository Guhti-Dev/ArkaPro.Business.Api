namespace ArkaPro.Business.Application.Interfaces;

/// <summary>ArkaPro.Financial.Api (rotas internas, chave do arkapro-api em Clients de lá).</summary>
public interface IFinancialClient
{
    bool Configured { get; }

    /// <summary>Apaga todo o financeiro da empresa. Devolve as linhas apagadas.</summary>
    Task<int> DeleteBusinessAsync(Guid businessId, CancellationToken cancellationToken = default);
}

/// <summary>Financeiro fora ou recusou a chamada; a mensagem pode ir para o painel como aviso.</summary>
public class FinancialServiceException : Exception
{
    public FinancialServiceException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>O que o Financeiro lê daqui (rota internal/financial): unidades da empresa. Clientes vêm do Customer.</summary>
public interface IFinancialDirectory
{
    Task<IReadOnlyList<Guid>> GetOperationalUnitsAsync(Guid businessId, CancellationToken cancellationToken = default);
}
