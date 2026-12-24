namespace ArkaPro.Business.Application.Interfaces;

public record StorageObject(Stream Content, string ContentType, long ContentLength);

public interface IStorageService
{
    /// <summary>Uploads content and returns the storage key.</summary>
    Task<string> UploadAsync(Stream content, string key, string contentType, CancellationToken cancellationToken = default);

    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Apaga todos os objetos cuja key começa com o prefixo. Devolve quantos apagou.</summary>
    Task<int> DeleteByPrefixAsync(string prefix, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the URL the client uses to fetch the object: the backend proxy
    /// path (/api/files/{key}, relative to the API base URL) or a public base
    /// URL when the bucket has its own domain.
    /// </summary>
    string GetUrl(string key);

    /// <summary>Streams an object directly from storage. Used by the file proxy.</summary>
    Task<StorageObject?> OpenReadAsync(string key, CancellationToken cancellationToken = default);
}
