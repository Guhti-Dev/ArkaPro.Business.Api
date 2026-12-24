using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Business.Domain.Entity.Document;

namespace ArkaPro.Business.Infrastructure.Persistence.Configurations;

public class BusinessDocumentConfiguration : IEntityTypeConfiguration<BusinessDocument>
{
    public void Configure(EntityTypeBuilder<BusinessDocument> builder)
    {
        builder.HasKey(bd => new { bd.BusinessId, bd.DocumentId });
        builder.Property(bd => bd.CreatedAt).IsRequired();

        builder.HasOne(bd => bd.Business)
               .WithMany(b => b.BusinessDocuments)
               .HasForeignKey(bd => bd.BusinessId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(bd => bd.Document)
               .WithMany()
               .HasForeignKey(bd => bd.DocumentId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
