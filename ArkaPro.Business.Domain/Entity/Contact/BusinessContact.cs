namespace ArkaPro.Business.Domain.Entity.Contact;

public class BusinessContact
{
    public Guid BusinessId { get; private set; }
    public Business.Business? Business { get; private set; }
    public Guid ContactId { get; private set; }
    public Contact? Contact { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private BusinessContact() { }

    public static BusinessContact Create(Guid businessId, Contact contact) =>
        new()
        {
            BusinessId = businessId,
            ContactId  = contact.Id,
            Contact    = contact,
            CreatedAt  = DateTime.UtcNow,
        };
}
