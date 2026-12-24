using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Infrastructure.Settings;

namespace ArkaPro.Business.Infrastructure.Storage;

public class CloudflareR2StorageService : IStorageService
{
    private readonly AmazonS3Client _client;
    private readonly CloudflareR2Settings _settings;

    public CloudflareR2StorageService(IOptions<CloudflareR2Settings> options)
    {
        _settings = options.Value;

        var config = new AmazonS3Config
        {
            ServiceURL                 = _settings.ServiceUrl,
            AuthenticationRegion       = _settings.Region,
            ForcePathStyle             = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        };

        var credentials = new BasicAWSCredentials(_settings.AccessKey, _settings.SecretKey);
        _client = new AmazonS3Client(credentials, config);
    }

    public async Task<string> UploadAsync(
        Stream content,
        string key,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        var request = new PutObjectRequest
        {
            BucketName                       = _settings.BucketName,
            Key                              = key,
            InputStream                      = buffer,
            ContentType                      = contentType,
            AutoCloseStream                  = false,
            DisablePayloadSigning            = true,
            DisableDefaultChecksumValidation = true,
        };

        await _client.PutObjectAsync(request, cancellationToken);
        return key;
    }

    public async Task<int> DeleteByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        // Prefixo vazio apagaria o bucket inteiro: nunca
        if (string.IsNullOrWhiteSpace(prefix) || prefix.Trim('/').Length == 0)
            throw new ArgumentException("Prefixo obrigatório.", nameof(prefix));

        var deleted = 0;
        string? token = null;
        do
        {
            var page = await _client.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName        = _settings.BucketName,
                Prefix            = prefix,
                ContinuationToken = token,
                MaxKeys           = 1000,
            }, cancellationToken);

            var keys = page.S3Objects?.Select(o => new KeyVersion { Key = o.Key }).ToList() ?? [];
            if (keys.Count > 0)
            {
                var result = await _client.DeleteObjectsAsync(new DeleteObjectsRequest
                {
                    BucketName = _settings.BucketName,
                    Objects    = keys,
                    Quiet      = true,
                }, cancellationToken);
                deleted += keys.Count - (result.DeleteErrors?.Count ?? 0);
            }
            token = page.IsTruncated == true ? page.NextContinuationToken : null;
        }
        while (token is not null);

        return deleted;
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await _client.DeleteObjectAsync(new DeleteObjectRequest
            {
                BucketName = _settings.BucketName,
                Key        = key,
            }, cancellationToken);
        }
        catch (AmazonS3Exception) { /* objeto pode não existir */ }
    }

    public string GetUrl(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return string.Empty;

        // Legado: se vier URL completa, devolve como veio
        if (key.StartsWith("http://") || key.StartsWith("https://")) return key;

        // Bucket público com domínio próprio
        if (!string.IsNullOrWhiteSpace(_settings.PublicBaseUrl))
            return $"{_settings.PublicBaseUrl.TrimEnd('/')}/{key}";

        // Proxy do próprio backend (resolve CORS, ATS, signing). Caminho relativo:
        // o cliente resolve contra a URL da API, então não depende de Host/Scheme
        // que chegam diferentes atrás do proxy.
        return $"/api/files/{key}";
    }

    public async Task<StorageObject?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.GetObjectAsync(new GetObjectRequest
            {
                BucketName = _settings.BucketName,
                Key        = key,
            }, cancellationToken);

            return new StorageObject(
                response.ResponseStream,
                response.Headers.ContentType ?? "application/octet-stream",
                response.ContentLength);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }
}
