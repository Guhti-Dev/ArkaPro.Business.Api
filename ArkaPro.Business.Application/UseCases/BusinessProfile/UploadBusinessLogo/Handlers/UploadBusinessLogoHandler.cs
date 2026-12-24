using ArkaPro.Business.Application.Caching;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Application.Services;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Contracts;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Interfaces;
using ArkaPro.Business.Domain.Exceptions;
using ArkaPro.Business.Domain.Interfaces;

namespace ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Handlers;

public class UploadBusinessLogoHandler : IUploadBusinessLogoHandler
{
    private readonly ICacheInvalidator _invalidator;
    private readonly IStorageService _storage;
    private readonly IBusinessProfileRepository _repo;
    private readonly IUnitOfWork _uow;

    public UploadBusinessLogoHandler(
        IStorageService storage,
        IBusinessProfileRepository repo,
        IUnitOfWork uow, ICacheInvalidator invalidator)
    {
        _storage = storage;
        _repo    = repo;
        _uow     = uow;
        _invalidator = invalidator;
    }

    public async Task<UploadBusinessLogoResult> HandleAsync(
        UploadBusinessLogoCommand cmd,
        CancellationToken cancellationToken = default)
    {
        var profile = await _repo.GetByBusinessIdAsync(cmd.BusinessId, cancellationToken)
            // O perfil é criado junto com o registro do usuário; se cai aqui
            // ou o registro ficou inconsistente, ou alguém apagou o profile
            // direto no banco.
            ?? throw new NotFoundException("Perfil da empresa não encontrado.");

        // Lê os bytes uma vez: valida o formato pelo conteúdo real e envia o mesmo buffer.
        using var buffer = new MemoryStream();
        await cmd.Content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();

        var format = ImageFormatDetector.Detect(bytes)
            ?? throw new DomainException("Formato não suportado. Use PNG, JPG ou WebP.");

        var newKey = BusinessLogoKey.Create(cmd.BusinessId, format.Extension);
        var previousKey = BusinessLogoKey.Normalize(profile.LogoUrl);

        await _storage.UploadAsync(new MemoryStream(bytes), newKey, format.ContentType, cancellationToken);

        try
        {
            // Armazenamos a KEY no banco; a URL é gerada na leitura
            profile.SetLogoUrl(newKey);
            await _uow.CommitAsync(cancellationToken);
        }
        catch
        {
            // Sem registro no banco, o objeto novo vira órfão: remove antes de propagar o erro.
            await _storage.DeleteAsync(newKey, cancellationToken);
            throw;
        }

        await _invalidator.BrandingChangedAsync(cmd.BusinessId, cancellationToken);

        // Só apaga a logo anterior depois que o banco já aponta para a nova.
        if (!string.IsNullOrWhiteSpace(previousKey) && previousKey != newKey)
            await _storage.DeleteAsync(previousKey, cancellationToken);

        return new UploadBusinessLogoResult(_storage.GetUrl(newKey));
    }
}
