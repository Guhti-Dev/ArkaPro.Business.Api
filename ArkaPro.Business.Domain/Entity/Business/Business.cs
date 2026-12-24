namespace ArkaPro.Business.Domain.Entity.Business;

public class Business
{
    public Guid Id { get; private set; }
    public BusinessType BusinessType { get; private set; }
    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }

    public BusinessProfile? Profile { get; set; }
    public List<OperationalUnit.OperationalUnit> OperationalUnits { get; private set; } = new();
    public List<Contact.BusinessContact> BusinessContacts { get; private set; } = new();
    public List<Document.BusinessDocument> BusinessDocuments { get; private set; } = new();
    public List<Address.BusinessAddress> BusinessAddresses { get; private set; } = new();

    private Business() { }

    /// <summary>
    /// Cria uma nova empresa. O nome legal/fantasia vive em <see cref="BusinessProfile.Name"/>,
    /// não na entidade Business — a Business é o "tenant root" identificado apenas pelo Id e Type.
    /// </summary>
    public static Business Create(BusinessType type, Guid? id = null)
    {
        return new Business
        {
            Id           = id is { } given && given != Guid.Empty ? given : Guid.NewGuid(),
            BusinessType = type,
            IsActive     = true,
            CreatedAt    = DateTime.UtcNow
        };
    }
}
