using ArkaPro.Business.Domain.Entity.Business;
using ArkaPro.Business.Domain.Entity.Document;

namespace ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Contracts;

/// <summary>
/// Organização nova, pedida pelo ArkaPro.App.Api (POST internal/organizations). O id vem de lá,
/// derivado do usuário e da Idempotency-Key: repetir o pedido com o mesmo id devolve o que já existe.
/// </summary>
public record CreateOrganizationCommand(
    Guid OrganizationId,
    Guid OwnerUserId,
    string Name,
    BusinessType Type,
    OrganizationAddressDto Address,
    OrganizationDocumentDto? Document);

public record OrganizationAddressDto(
    string PostalCode,
    string PublicPlace,
    string Number,
    string City,
    string State,
    string Country);

public record OrganizationDocumentDto(string Number, DocumentType Type);

/// <summary>Organização criada (ou já existente) e se esta chamada criou.</summary>
public record CreateOrganizationResult(Guid OrganizationId, bool Created);
