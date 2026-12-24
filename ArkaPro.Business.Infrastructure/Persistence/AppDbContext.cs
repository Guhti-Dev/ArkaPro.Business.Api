using Microsoft.EntityFrameworkCore;
using ArkaPro.Business.Domain.Entity.Address;
using ArkaPro.Business.Domain.Entity.Business;
using ArkaPro.Business.Domain.Entity.Contact;
using ArkaPro.Business.Domain.Entity.Document;
using ArkaPro.Business.Domain.Entity.OperationalUnit;
using ArkaPro.Business.Domain.Entity.Staff;
using ArkaPro.Business.Infrastructure.Persistence.Import;

using BusinessEntity = ArkaPro.Business.Domain.Entity.Business.Business;

namespace ArkaPro.Business.Infrastructure.Persistence;

/// <summary>Banco ARKAPRO_BUSINESS: empresa, perfil, unidades, equipe e onboarding.</summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<BusinessEntity> Businesses => Set<BusinessEntity>();
    public DbSet<BusinessProfile> BusinessProfiles => Set<BusinessProfile>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<BusinessAddress> BusinessAddresses => Set<BusinessAddress>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<BusinessContact> BusinessContacts => Set<BusinessContact>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<BusinessDocument> BusinessDocuments => Set<BusinessDocument>();
    public DbSet<OperationalUnit> OperationalUnits => Set<OperationalUnit>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<StaffOperationalUnit> StaffOperationalUnits => Set<StaffOperationalUnit>();
    public DbSet<BusinessOnboarding> BusinessOnboardings => Set<BusinessOnboarding>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Nomes de tabelas/colunas em pt-BR (MAIÚSCULAS) — ver DatabaseNames.cs.
        DatabaseNames.Apply(modelBuilder);
    }
}
