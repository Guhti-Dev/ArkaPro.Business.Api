namespace ArkaPro.Business.Domain.Entity.Staff;

public class StaffOperationalUnit
{
    public Guid StaffId { get; private set; }
    public Staff? Staff { get; private set; }
    public Guid OperationalUnitId { get; private set; }
    public OperationalUnit.OperationalUnit? OperationalUnit { get; private set; }
    public StaffRole? Role { get; private set; }
    public DateTime? StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public bool? IsPrimary { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }

    private StaffOperationalUnit() { }

    public static StaffOperationalUnit Create(
        Staff staff,
        OperationalUnit.OperationalUnit operationalUnit,
        StaffRole? role = null,
        bool isPrimary = false)
    {
        return new StaffOperationalUnit
        {
            StaffId = staff.Id,
            Staff = staff,
            OperationalUnitId = operationalUnit.Id,
            OperationalUnit = operationalUnit,
            Role = role,
            StartDate = DateTime.UtcNow,
            IsPrimary = isPrimary,
            CreatedAt = DateTime.UtcNow
        };
    }
}
