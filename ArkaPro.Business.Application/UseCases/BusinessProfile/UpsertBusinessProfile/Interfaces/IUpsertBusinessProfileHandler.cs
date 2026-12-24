using ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Contracts;

namespace ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Interfaces;

public interface IUpsertBusinessProfileHandler
{
    Task HandleAsync(UpsertBusinessProfileCommand command, CancellationToken cancellationToken = default);
}
