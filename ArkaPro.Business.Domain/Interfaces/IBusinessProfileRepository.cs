using ArkaPro.Business.Domain.Entity.Business;
using ArkaPro.Business.Domain.Entity.Document;

namespace ArkaPro.Business.Domain.Interfaces;

public interface IBusinessProfileRepository
{
    Task<BusinessProfile?> GetByBusinessIdAsync(Guid businessId, CancellationToken cancellationToken = default);
    Task AddAsync(BusinessProfile profile, CancellationToken cancellationToken = default);
    Task UpsertDocumentAsync(Guid businessId, string documentNumber, DocumentType documentType, CancellationToken cancellationToken = default);
    Task UpsertAddressAsync(Guid businessId, string? postalCode, string? publicPlace, string? addressNumber, string? complement, string? neighborhood, string? city, string? state, CancellationToken cancellationToken = default);

    /// <summary>
    /// Upsert dos contatos (telefone/e-mail) da empresa. Valor nulo/vazio
    /// remove o contato existente daquele tipo. Mantém só um contato por tipo.
    /// </summary>
    Task UpsertContactsAsync(Guid businessId, string? phone, string? email, CancellationToken cancellationToken = default);
}
