using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Business.Domain.Entity.Address;

namespace ArkaPro.Business.Infrastructure.Persistence.Configurations;

public class BusinessAddressConfiguration : IEntityTypeConfiguration<BusinessAddress>
{
    public void Configure(EntityTypeBuilder<BusinessAddress> builder)
    {
        builder.HasKey(ba => new { ba.BusinessId, ba.AddressId });
        builder.Property(ba => ba.CreatedAt).IsRequired();

        builder.HasOne(ba => ba.Business)
               .WithMany(b => b.BusinessAddresses)
               .HasForeignKey(ba => ba.BusinessId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ba => ba.Address)
               .WithMany()
               .HasForeignKey(ba => ba.AddressId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
