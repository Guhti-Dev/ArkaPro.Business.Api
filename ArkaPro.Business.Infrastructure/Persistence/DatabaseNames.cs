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

/// <summary>
/// Mapa único entidade (inglês, API) → banco (pt-BR, MAIÚSCULAS).
///
/// Prefixo só onde acrescenta sentido: CD_ identificador/código, DSC_ texto
/// descritivo, DT_ data. O resto usa o nome direto (NOME, STATUS, TIPO, TOTAL,
/// LUCRO, QUANTIDADE, ATIVO…), já claro dentro da tabela.
///
/// Toda entidade e propriedade mapeada pelo EF PRECISA estar aqui — senão a
/// API não sobe (ver <see cref="Apply"/>). PK/FK/índices seguem a convenção do
/// EF a partir destes nomes (PK_TABELA, FK_TABELA_REF_COLUNA, IX_TABELA_COLUNA).
/// </summary>
public static class DatabaseNames
{
    /// <summary>Colunas de auditoria — mesmo nome em todas as tabelas.</summary>
    private static readonly Dictionary<string, string> Audit = new()
    {
        ["CreatedAt"]        = "DT_CRIACAO",
        ["UpdatedAt"]        = "DT_ATUALIZACAO",
        ["CreatedByUserId"]  = "CD_USUARIO_CRIACAO",
        ["UpdatedByUserId"]  = "CD_USUARIO_ATUALIZACAO",
        ["CreatedByStaffId"] = "CD_COLABORADOR_CRIACAO",
        ["UpdatedByStaffId"] = "CD_COLABORADOR_ATUALIZACAO",
    };

    private static readonly Dictionary<Type, (string Table, Dictionary<string, string> Columns)> Map = new()
    {
        
        // ── Empresa e unidades ──────────────────────────────────────────────
        [typeof(BusinessEntity)] = ("EMPRESA", new()
        {
            ["Id"]           = "CD_EMPRESA",
            ["BusinessType"] = "TIPO",
            ["IsActive"]     = "ATIVO",
        }),
        [typeof(BusinessProfile)] = ("EMPRESA_PERFIL", new()
        {
            ["Id"]         = "CD_EMPRESA_PERFIL",
            ["BusinessId"] = "CD_EMPRESA",
            ["Name"]       = "NOME",
            ["TaxRegime"]  = "REGIME_TRIBUTARIO",
            ["LogoUrl"]    = "URL_LOGO",
        }),
        [typeof(OperationalUnit)] = ("UNIDADE_OPERACIONAL", new()
        {
            ["Id"]                  = "CD_UNIDADE_OPERACIONAL",
            ["BusinessId"]          = "CD_EMPRESA",
            ["AddressId"]           = "CD_ENDERECO",
            ["OperationalUnitType"] = "TIPO",
            ["IsActive"]            = "ATIVO",
        }),
        [typeof(Staff)] = ("COLABORADOR", new()
        {
            ["Id"]       = "CD_COLABORADOR",
            ["UserId"]   = "CD_USUARIO",
            ["Status"]   = "STATUS",
            ["IsActive"] = "ATIVO",
        }),
        [typeof(StaffOperationalUnit)] = ("COLABORADOR_UNIDADE_OPERACIONAL", new()
        {
            ["StaffId"]           = "CD_COLABORADOR",
            ["OperationalUnitId"] = "CD_UNIDADE_OPERACIONAL",
            ["Role"]              = "FUNCAO",
            ["IsPrimary"]         = "PRINCIPAL",
            ["StartDate"]         = "DT_INICIO",
            ["EndDate"]           = "DT_FIM",
        }),


        // ── Endereços, contatos e documentos ────────────────────────────────
        [typeof(Address)] = ("ENDERECO", new()
        {
            ["Id"]           = "CD_ENDERECO",
            ["PostalCode"]   = "CEP",
            ["PublicPlace"]  = "LOGRADOURO",
            ["Number"]       = "NUMERO",
            ["Complement"]   = "COMPLEMENTO",
            ["Neighborhood"] = "BAIRRO",
            ["City"]         = "CIDADE",
            ["State"]        = "UF",
            ["Country"]      = "PAIS",
        }),
        [typeof(BusinessAddress)] = ("EMPRESA_ENDERECO", new()
        {
            ["BusinessId"] = "CD_EMPRESA",
            ["AddressId"]  = "CD_ENDERECO",
        }),
        [typeof(Contact)] = ("CONTATO", new()
        {
            ["Id"]        = "CD_CONTATO",
            ["Type"]      = "TIPO",
            ["Value"]     = "DSC_CONTATO",
            ["IsPrimary"] = "PRINCIPAL",
        }),
        [typeof(BusinessContact)] = ("EMPRESA_CONTATO", new()
        {
            ["BusinessId"] = "CD_EMPRESA",
            ["ContactId"]  = "CD_CONTATO",
        }),
        [typeof(Document)] = ("DOCUMENTO", new()
        {
            ["Id"]        = "CD_DOCUMENTO",
            ["Type"]      = "TIPO",
            ["Number"]    = "NUMERO",
            ["IsPrimary"] = "PRINCIPAL",
        }),
        [typeof(BusinessDocument)] = ("EMPRESA_DOCUMENTO", new()
        {
            ["BusinessId"] = "CD_EMPRESA",
            ["DocumentId"] = "CD_DOCUMENTO",
        }),

        // Cópia do banco principal (uma vez só)
        [typeof(ImportRun)] = ("IMPORTACAO", new()
        {
            ["Name"]       = "NOME",
            ["ImportedAt"] = "DT_IMPORTACAO",
            ["Counts"]     = "CONTAGENS",
        }),
        [typeof(BusinessOnboarding)] = ("ONBOARDING_EMPRESA", new()
        {
            ["BusinessId"]    = "CD_EMPRESA",
            ["Enabled"]       = "ATIVO",
            ["WelcomeSeenAt"] = "DT_BOAS_VINDAS",
        }),
    };

    /// <summary>
    /// Aplica os nomes do mapa a todas as entidades do modelo. Lança exceção se
    /// alguma entidade ou propriedade não estiver mapeada, para que nenhuma
    /// coluna nova fuja do padrão.
    /// </summary>
    public static void Apply(ModelBuilder modelBuilder)
    {
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            if (!Map.TryGetValue(entity.ClrType, out var names))
                throw new InvalidOperationException(
                    $"Entidade '{entity.ClrType.Name}' sem nome de tabela em {nameof(DatabaseNames)}.");

            entity.SetTableName(names.Table);

            foreach (var property in entity.GetProperties())
            {
                if (!names.Columns.TryGetValue(property.Name, out var column)
                    && !Audit.TryGetValue(property.Name, out column))
                    throw new InvalidOperationException(
                        $"Propriedade '{entity.ClrType.Name}.{property.Name}' sem nome de coluna em {nameof(DatabaseNames)}.");

                property.SetColumnName(column);
            }
        }

        // Restrições: PK_TABELA (convenção do EF), FK_TABELA_COLUNA (a coluna
        // CD_X já diz a tabela referenciada), IX_TABELA_COLUNA e, para índice
        // único composto, UK_TABELA — mantém tudo abaixo do limite do Postgres.
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            var table = entity.GetTableName()!;

            foreach (var fk in entity.GetForeignKeys())
                fk.SetConstraintName($"FK_{table}_{string.Join("_", fk.Properties.Select(p => p.GetColumnName()))}");

            foreach (var index in entity.GetIndexes().Where(i => i.IsUnique && i.Properties.Count > 1))
                index.SetDatabaseName($"UK_{table}");

            var names = entity.GetKeys().Select(k => k.GetName())
                .Concat(entity.GetForeignKeys().Select(fk => fk.GetConstraintName()))
                .Concat(entity.GetIndexes().Select(i => i.GetDatabaseName()))
                .Append(table);
            var tooLong = names.FirstOrDefault(n => n is not null && n.Length > MaxIdentifierLength);
            if (tooLong is not null)
                throw new InvalidOperationException(
                    $"Nome '{tooLong}' passa de {MaxIdentifierLength} caracteres (limite do PostgreSQL).");
        }
    }

    private const int MaxIdentifierLength = 63;
}
