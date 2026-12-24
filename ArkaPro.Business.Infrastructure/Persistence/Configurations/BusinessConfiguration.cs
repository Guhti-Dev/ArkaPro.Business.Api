using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Business.Domain.Entity.Business;

using BusinessEntity = ArkaPro.Business.Domain.Entity.Business.Business;

namespace ArkaPro.Business.Infrastructure.Persistence.Configurations;

public class BusinessConfiguration : IEntityTypeConfiguration<BusinessEntity>
{
    public void Configure(EntityTypeBuilder<BusinessEntity> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.BusinessType).IsRequired().HasConversion<string>().HasMaxLength(50);
        builder.Property(b => b.IsActive).IsRequired();
        builder.Property(b => b.CreatedAt).IsRequired();
    }
}
