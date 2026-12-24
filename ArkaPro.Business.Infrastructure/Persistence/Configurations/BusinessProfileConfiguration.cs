using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Business.Domain.Entity.Business;

namespace ArkaPro.Business.Infrastructure.Persistence.Configurations;

public class BusinessProfileConfiguration : IEntityTypeConfiguration<BusinessProfile>
{
    public void Configure(EntityTypeBuilder<BusinessProfile> builder)
    {
        builder.HasKey(p => p.Id);
        builder.HasIndex(p => p.BusinessId).IsUnique();

        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.TaxRegime).HasConversion<string>().HasMaxLength(50);
        builder.Property(p => p.LogoUrl).HasMaxLength(1000);
        builder.Property(p => p.CreatedAt).IsRequired();

        builder.HasOne(p => p.Business)
               .WithOne(b => b.Profile)
               .HasForeignKey<BusinessProfile>(p => p.BusinessId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
