namespace ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Contracts;

public record UpsertBusinessProfileCommand(
    Guid BusinessId,
    string Name,
    string? DocumentNumber,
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
    string? State
);
