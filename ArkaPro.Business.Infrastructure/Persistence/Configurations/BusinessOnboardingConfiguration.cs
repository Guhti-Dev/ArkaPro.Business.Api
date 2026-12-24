using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Business.Domain.Entity.Business;

namespace ArkaPro.Business.Infrastructure.Persistence.Configurations;

public class BusinessOnboardingConfiguration : IEntityTypeConfiguration<BusinessOnboarding>
{
    public void Configure(EntityTypeBuilder<BusinessOnboarding> builder)
    {
        builder.HasKey(o => o.BusinessId);
        builder.Property(o => o.CreatedAt).IsRequired();
        builder.Ignore(o => o.ShouldShowWelcome);
        builder.HasOne<ArkaPro.Business.Domain.Entity.Business.Business>().WithOne().HasForeignKey<BusinessOnboarding>(o => o.BusinessId).OnDelete(DeleteBehavior.Cascade);
    }
}
