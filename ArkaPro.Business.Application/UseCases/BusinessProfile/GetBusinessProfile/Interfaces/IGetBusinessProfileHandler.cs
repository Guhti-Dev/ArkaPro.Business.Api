using ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Contracts;

namespace ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Interfaces;

public interface IGetBusinessProfileHandler
{
    Task<GetBusinessProfileResult> HandleAsync(GetBusinessProfileQuery query, CancellationToken cancellationToken = default);
}
