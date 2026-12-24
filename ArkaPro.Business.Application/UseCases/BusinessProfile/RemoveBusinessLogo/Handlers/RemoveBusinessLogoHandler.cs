using ArkaPro.Business.Application.Caching;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Application.Services;
using ArkaPro.Business.Application.UseCases.BusinessProfile.RemoveBusinessLogo.Contracts;
using ArkaPro.Business.Application.UseCases.BusinessProfile.RemoveBusinessLogo.Interfaces;
using ArkaPro.Business.Domain.Interfaces;

namespace ArkaPro.Business.Application.UseCases.BusinessProfile.RemoveBusinessLogo.Handlers;

public class RemoveBusinessLogoHandler : IRemoveBusinessLogoHandler
{
    private readonly ICacheInvalidator _invalidator;
    private readonly IStorageService _storage;
    private readonly IBusinessProfileRepository _repo;
    private readonly IUnitOfWork _uow;

    public RemoveBusinessLogoHandler(
        IStorageService storage,
        IBusinessProfileRepository repo,
        IUnitOfWork uow, ICacheInvalidator invalidator)
    {
        _storage = storage;
        _repo    = repo;
        _uow     = uow;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(
        RemoveBusinessLogoCommand cmd,
        CancellationToken cancellationToken = default)
    {
        var profile = await _repo.GetByBusinessIdAsync(cmd.BusinessId, cancellationToken);
        if (profile?.LogoUrl is null) return;

        var key = BusinessLogoKey.Normalize(profile.LogoUrl);

        // Remove a referência primeiro: se o storage falhar, o banco não aponta para um arquivo já apagado.
        profile.SetLogoUrl(null);
        await _uow.CommitAsync(cancellationToken);
        await _invalidator.BrandingChangedAsync(cmd.BusinessId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(key))
            await _storage.DeleteAsync(key, cancellationToken);
    }
}
