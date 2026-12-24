using ArkaPro.Business.Domain.Exceptions;

namespace ArkaPro.Business.Domain.Entity.Business;

/// <summary>
/// Perfil/dados públicos da empresa.
///
/// O nome (Name) vive aqui — não em <see cref="Business"/> — porque o que aparece
/// em PDFs, link público e onboarding é o nome comercial; Business em si é só o
/// tenant root identificado por Id.
///
/// Contato (telefone/e-mail) **não vive aqui** — é normalizado em
/// <see cref="Domain.Entity.Contact.Contact"/> e ligado via
/// <see cref="Domain.Entity.Contact.BusinessContact"/>.
/// </summary>
public class BusinessProfile
{
    public Guid Id { get; private set; }
    public Guid BusinessId { get; private set; }
    public Business? Business { get; private set; }

    public string Name { get; private set; } = string.Empty;
    public TaxRegime? TaxRegime { get; private set; }
    public string? LogoUrl { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private BusinessProfile() { }

    public static BusinessProfile Create(Guid businessId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome da empresa é obrigatório.");

        return new BusinessProfile
        {
            Id         = Guid.NewGuid(),
            BusinessId = businessId,
            Name       = name.Trim(),
            CreatedAt  = DateTime.UtcNow,
        };
    }

    public void Update(string name, TaxRegime? taxRegime)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome da empresa é obrigatório.");

        Name      = name.Trim();
        TaxRegime = taxRegime;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetLogoUrl(string? logoUrl)
    {
        LogoUrl   = logoUrl;
        UpdatedAt = DateTime.UtcNow;
    }
}
