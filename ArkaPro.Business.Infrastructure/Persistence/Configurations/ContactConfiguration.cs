using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Business.Domain.Entity.Contact;

namespace ArkaPro.Business.Infrastructure.Persistence.Configurations;

public class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Value).IsRequired().HasMaxLength(150);
        builder.Property(c => c.Type).IsRequired().HasConversion<string>().HasMaxLength(50);
        builder.Property(c => c.IsPrimary).IsRequired();
        builder.Property(c => c.CreatedAt).IsRequired();
    }
}
