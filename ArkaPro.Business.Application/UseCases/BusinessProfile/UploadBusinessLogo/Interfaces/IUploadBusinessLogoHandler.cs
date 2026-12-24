using ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Contracts;

namespace ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Interfaces;

public interface IUploadBusinessLogoHandler
{
    Task<UploadBusinessLogoResult> HandleAsync(
        UploadBusinessLogoCommand command,
        CancellationToken cancellationToken = default);
}
