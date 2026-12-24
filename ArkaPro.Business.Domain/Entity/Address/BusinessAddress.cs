namespace ArkaPro.Business.Domain.Entity.Address;

public class BusinessAddress
{
    public Guid BusinessId { get; private set; }
    public Business.Business? Business { get; private set; }
    public Guid AddressId { get; private set; }
    public Address? Address { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private BusinessAddress() { }

    public static BusinessAddress Create(Guid businessId, Address address) =>
        new()
        {
            BusinessId = businessId,
            AddressId  = address.Id,
            Address    = address,
            CreatedAt  = DateTime.UtcNow,
        };
}
