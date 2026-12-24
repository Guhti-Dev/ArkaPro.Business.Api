namespace ArkaPro.Business.Domain.Entity.OperationalUnit;

public class OperationalUnit
{
    public Guid Id { get; private set; }
    public Guid BusinessId { get; private set; }
    public Business.Business? Business { get; private set; }
    public OperationalUnitType OperationalUnitType { get; private set; }
    public Guid? AddressId { get; private set; }
    public Address.Address? Address { get; private set; }
    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }

    public List<Staff.StaffOperationalUnit> StaffOperationalUnits { get; private set; } = new();

    private OperationalUnit() { }

    public static OperationalUnit Create(Guid businessId, OperationalUnitType type)
    {
        return new OperationalUnit
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            OperationalUnitType = type,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void AssignAddress(Address.Address address)
    {
        AddressId = address.Id;
        Address = address;
    }
}
