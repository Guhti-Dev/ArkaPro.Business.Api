using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Business.Domain.Entity.Staff;

namespace ArkaPro.Business.Infrastructure.Persistence.Configurations;

public class StaffOperationalUnitConfiguration : IEntityTypeConfiguration<StaffOperationalUnit>
{
    public void Configure(EntityTypeBuilder<StaffOperationalUnit> builder)
    {
        builder.HasKey(sou => new { sou.StaffId, sou.OperationalUnitId });
        builder.Property(sou => sou.Role).HasConversion<string>().HasMaxLength(50);
        builder.Property(sou => sou.CreatedAt).IsRequired();
        builder.HasIndex(sou => new { sou.StaffId, sou.OperationalUnitId }).IsUnique();
        builder.HasOne(sou => sou.Staff)
               .WithMany(s => s.OperationalUnits)
               .HasForeignKey(sou => sou.StaffId)
               .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(sou => sou.OperationalUnit)
               .WithMany(ou => ou.StaffOperationalUnits)
               .HasForeignKey(sou => sou.OperationalUnitId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
