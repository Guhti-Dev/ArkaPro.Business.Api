using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Business.Domain.Entity.Contact;

namespace ArkaPro.Business.Infrastructure.Persistence.Configurations;

public class BusinessContactConfiguration : IEntityTypeConfiguration<BusinessContact>
{
    public void Configure(EntityTypeBuilder<BusinessContact> builder)
    {
        builder.HasKey(bc => new { bc.BusinessId, bc.ContactId });
        builder.Property(bc => bc.CreatedAt).IsRequired();

        builder.HasOne(bc => bc.Business)
               .WithMany(b => b.BusinessContacts)
               .HasForeignKey(bc => bc.BusinessId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(bc => bc.Contact)
               .WithMany()
               .HasForeignKey(bc => bc.ContactId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
