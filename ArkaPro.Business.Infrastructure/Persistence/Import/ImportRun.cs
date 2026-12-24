using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArkaPro.Business.Infrastructure.Persistence.Import;

/// <summary>
/// Cópia do banco principal (monólito) já feita? Uma linha por importação: a próxima
/// subida não importa de novo. Guarda as contagens de origem e destino de cada tabela.
/// </summary>
public class ImportRun
{
    public string Name { get; set; } = string.Empty;
    public DateTime ImportedAt { get; set; }
    /// <summary>JSON: { "TABELA": { "origem": n, "destino": n } }</summary>
    public string Counts { get; set; } = "{}";
}

public class ImportRunConfiguration : IEntityTypeConfiguration<ImportRun>
{
    public void Configure(EntityTypeBuilder<ImportRun> builder)
    {
        builder.HasKey(i => i.Name);
        builder.Property(i => i.Name).HasMaxLength(50);
        builder.Property(i => i.Counts).HasColumnType("jsonb").IsRequired();
    }
}
