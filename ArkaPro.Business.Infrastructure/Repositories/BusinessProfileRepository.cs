using Microsoft.EntityFrameworkCore;
using ArkaPro.Business.Domain.Entity.Address;
using ArkaPro.Business.Domain.Entity.Business;
using ArkaPro.Business.Domain.Entity.Contact;
using ArkaPro.Business.Domain.Entity.Document;
using ArkaPro.Business.Domain.Interfaces;
using ArkaPro.Business.Infrastructure.Persistence;

namespace ArkaPro.Business.Infrastructure.Repositories;

public class BusinessProfileRepository : IBusinessProfileRepository
{
    private readonly AppDbContext _context;

    public BusinessProfileRepository(AppDbContext context) => _context = context;

    public async Task<BusinessProfile?> GetByBusinessIdAsync(
        Guid businessId, CancellationToken cancellationToken = default)
        => await _context.BusinessProfiles
            .Include(p => p.Business)
                .ThenInclude(b => b!.BusinessDocuments)
                    .ThenInclude(bd => bd.Document)
            .Include(p => p.Business)
                .ThenInclude(b => b!.BusinessAddresses)
                    .ThenInclude(ba => ba.Address)
            .Include(p => p.Business)
                .ThenInclude(b => b!.BusinessContacts)
                    .ThenInclude(bc => bc.Contact)
            .FirstOrDefaultAsync(p => p.BusinessId == businessId, cancellationToken);

    public async Task AddAsync(BusinessProfile profile, CancellationToken cancellationToken = default)
        => await _context.BusinessProfiles.AddAsync(profile, cancellationToken);

    public async Task UpsertDocumentAsync(
        Guid businessId,
        string documentNumber,
        DocumentType documentType,
        CancellationToken cancellationToken = default)
    {
        var existing = await _context.BusinessDocuments
            .Include(bd => bd.Document)
            .FirstOrDefaultAsync(bd => bd.BusinessId == businessId, cancellationToken);

        if (existing is not null)
        {
            existing.Document!.Update(documentNumber, documentType);
        }
        else
        {
            var doc    = Document.Create(documentNumber, documentType, isPrimary: true);
            var bizDoc = BusinessDocument.Create(businessId, doc);
            await _context.BusinessDocuments.AddAsync(bizDoc, cancellationToken);
        }
    }

    public async Task UpsertAddressAsync(
        Guid businessId,
        string? postalCode,
        string? publicPlace,
        string? addressNumber,
        string? complement,
        string? neighborhood,
        string? city,
        string? state,
        CancellationToken cancellationToken = default)
    {
        var existing = await _context.BusinessAddresses
            .Include(ba => ba.Address)
            .FirstOrDefaultAsync(ba => ba.BusinessId == businessId, cancellationToken);

        if (existing is not null)
        {
            existing.Address!.Update(postalCode, publicPlace, addressNumber, complement, neighborhood, city, state);
        }
        else
        {
            var addr    = Address.Create(postalCode ?? "", publicPlace ?? "", addressNumber ?? "", city ?? "", state ?? "", "Brasil", complement, neighborhood);
            var bizAddr = BusinessAddress.Create(businessId, addr);
            await _context.BusinessAddresses.AddAsync(bizAddr, cancellationToken);
        }
    }

    public async Task UpsertContactsAsync(
        Guid businessId,
        string? phone,
        string? email,
        CancellationToken cancellationToken = default)
    {
        // Carrega o que já existe pra esse business, com Contact join pra saber o tipo
        var existing = await _context.BusinessContacts
            .Include(bc => bc.Contact)
            .Where(bc => bc.BusinessId == businessId)
            .ToListAsync(cancellationToken);

        await UpsertSingleContact(businessId, ContactType.Phone, phone, existing, cancellationToken);
        await UpsertSingleContact(businessId, ContactType.Email, email, existing, cancellationToken);
    }

    private async Task UpsertSingleContact(
        Guid businessId,
        ContactType type,
        string? value,
        List<BusinessContact> existing,
        CancellationToken cancellationToken)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        var current = existing.FirstOrDefault(bc => bc.Contact?.Type == type);

        if (trimmed is null)
        {
            // Sem valor → remove o existente (se houver) pra não ficar contato órfão visível
            if (current is not null)
            {
                _context.BusinessContacts.Remove(current);
                if (current.Contact is not null)
                    _context.Contacts.Remove(current.Contact);
            }
            return;
        }

        if (current?.Contact is not null)
        {
            // Atualização in-place via reflexão de campo privado seria feia; melhor recriar
            // só se o valor mudou.
            if (!string.Equals(current.Contact.Value, NormalizeFor(type, trimmed), StringComparison.OrdinalIgnoreCase))
            {
                _context.BusinessContacts.Remove(current);
                _context.Contacts.Remove(current.Contact);
                await AddContact(businessId, type, trimmed, cancellationToken);
            }
        }
        else
        {
            await AddContact(businessId, type, trimmed, cancellationToken);
        }
    }

    private async Task AddContact(Guid businessId, ContactType type, string value, CancellationToken cancellationToken)
    {
        var contact = type == ContactType.Email
            ? Contact.CreateEmail(value, isPrimary: true)
            : Contact.CreatePhone(value, isPrimary: true);
        await _context.Contacts.AddAsync(contact, cancellationToken);
        await _context.BusinessContacts.AddAsync(BusinessContact.Create(businessId, contact), cancellationToken);
    }

    private static string NormalizeFor(ContactType type, string value)
        => type == ContactType.Email ? value.ToLowerInvariant() : value;
}
