namespace ArkaPro.Business.Application.Interfaces;

/// <summary>ArkaPro.Auth.Api, rotas internal/accounts (chave do arkapro-api em Clients de lá).</summary>
public interface IAuthAccountsClient
{
    /// <summary>Exclui a conta de acesso (senha, Google, sessões). Conta inexistente não é erro.</summary>
    Task DeleteAccountAsync(Guid accountId, CancellationToken cancellationToken = default);
}

/// <summary>Auth fora ou recusou a chamada; a mensagem pode ir para o painel como aviso.</summary>
public class AuthServiceException : Exception
{
    public AuthServiceException(string message, Exception? inner = null) : base(message, inner) { }
}
