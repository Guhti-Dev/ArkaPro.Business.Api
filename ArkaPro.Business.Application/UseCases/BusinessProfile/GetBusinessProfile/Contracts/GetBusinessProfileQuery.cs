namespace ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Contracts;

public record GetBusinessProfileQuery(Guid BusinessId);

public record GetBusinessProfileResult(
    string? Name,
    string? Document,
    string? DocumentType,
    string? TaxRegime,
    string? Phone,
    string? Email,
    string? PostalCode,
    string? Street,
    string? AddressNumber,
    string? Complement,
    string? Neighborhood,
    string? City,
    string? State,
    string? LogoUrl
);
