using ArkaPro.Business.Application.Caching;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Contracts;
using ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Interfaces;
using ArkaPro.Business.Domain.Entity.Contact;
using ArkaPro.Business.Domain.Interfaces;

namespace ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Handlers;

public class GetBusinessProfileHandler : IGetBusinessProfileHandler
{
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly IBusinessProfileRepository _repo;
    private readonly IStorageService _storage;

    public GetBusinessProfileHandler(IBusinessProfileRepository repo, IStorageService storage, ICacheService cache, CacheKeys keys)
    {
        _repo    = repo;
        _storage = storage;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetBusinessProfileResult> HandleAsync(
        GetBusinessProfileQuery query, CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "business-profile", null, cancellationToken, CacheArea.Branding);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.Reference, cancellationToken);
    }

    private async Task<GetBusinessProfileResult> LoadAsync(
        GetBusinessProfileQuery query, CancellationToken cancellationToken = default)
    {
        var p = await _repo.GetByBusinessIdAsync(query.BusinessId, cancellationToken);

        var doc  = p?.Business?.BusinessDocuments.FirstOrDefault()?.Document;
        var addr = p?.Business?.BusinessAddresses.FirstOrDefault()?.Address;

        // Contatos vivem em BusinessContacts.Contact — buscar por tipo.
        var contacts = p?.Business?.BusinessContacts.Select(bc => bc.Contact).Where(c => c is not null) ?? [];
        var phone = contacts.FirstOrDefault(c => c!.Type == ContactType.Phone)?.Value;
        var email = contacts.FirstOrDefault(c => c!.Type == ContactType.Email)?.Value;

        var logoUrl = !string.IsNullOrWhiteSpace(p?.LogoUrl)
            ? _storage.GetUrl(p!.LogoUrl!)
            : null;

        return new GetBusinessProfileResult(
            p?.Name,
            doc?.Number,
            doc?.Type.ToString(),
            p?.TaxRegime?.ToString(),
            phone,
            email,
            addr?.PostalCode,
            addr?.PublicPlace,
            addr?.Number,
            addr?.Complement,
            addr?.Neighborhood,
            addr?.City,
            addr?.State,
            logoUrl);
    }
}
