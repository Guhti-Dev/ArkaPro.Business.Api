namespace ArkaPro.Business.Domain.Entity.Staff;

public class Staff
{
    public Guid Id { get; private set; }
    /// <summary>Usuário (ArkaPro.Customer.Api). Referência externa: todo colaborador é um usuário.</summary>
    public Guid UserId { get; private set; }
    public StaffStatus Status { get; private set; }
    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public Guid? CreatedByUserId { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }

    public List<StaffOperationalUnit> OperationalUnits { get; private set; } = new();

    private Staff() { }

    public static Staff Create(Guid userId)
    {
        return new Staff
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Status = StaffStatus.Active,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }
}
