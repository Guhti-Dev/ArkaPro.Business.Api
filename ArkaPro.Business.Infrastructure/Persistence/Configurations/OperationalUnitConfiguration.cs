using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Business.Domain.Entity.OperationalUnit;

namespace ArkaPro.Business.Infrastructure.Persistence.Configurations;

public class OperationalUnitConfiguration : IEntityTypeConfiguration<OperationalUnit>
{
    public void Configure(EntityTypeBuilder<OperationalUnit> builder)
    {
        builder.HasKey(ou => ou.Id);
        builder.Property(ou => ou.OperationalUnitType).IsRequired().HasConversion<string>().HasMaxLength(50);
        builder.Property(ou => ou.IsActive).IsRequired();
        builder.Property(ou => ou.CreatedAt).IsRequired();
        builder.HasIndex(ou => ou.BusinessId);
        builder.HasOne(ou => ou.Business)
               .WithMany(b => b.OperationalUnits)
               .HasForeignKey(ou => ou.BusinessId)
               .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(ou => ou.Address)
               .WithMany()
               .HasForeignKey(ou => ou.AddressId)
               .OnDelete(DeleteBehavior.SetNull)
               .IsRequired(false);
    }
}
