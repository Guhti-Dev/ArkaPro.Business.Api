using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Contracts;

namespace ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Interfaces;

public interface ICreateOrganizationHandler
{
    Task<CreateOrganizationResult> HandleAsync(CreateOrganizationCommand command, CancellationToken cancellationToken = default);
}
