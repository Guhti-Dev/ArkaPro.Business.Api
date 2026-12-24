namespace ArkaPro.Business.Domain.Interfaces;

public interface IDocumentRepository
{
    /// <summary>Documento já usado por alguma empresa (aqui) ou pessoa (no Customer)?</summary>
    Task<bool> IsDocumentExist(string documentNumber, CancellationToken cancellationToken);
}
