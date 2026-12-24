using ArkaPro.Business.Application.UseCases.BusinessProfile.RemoveBusinessLogo.Contracts;

namespace ArkaPro.Business.Application.UseCases.BusinessProfile.RemoveBusinessLogo.Interfaces;

public interface IRemoveBusinessLogoHandler
{
    Task HandleAsync(RemoveBusinessLogoCommand command, CancellationToken cancellationToken = default);
}
