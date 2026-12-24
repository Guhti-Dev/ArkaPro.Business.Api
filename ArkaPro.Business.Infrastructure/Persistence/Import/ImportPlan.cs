namespace ArkaPro.Business.Infrastructure.Persistence.Import;

/// <summary>Recorte do Business no banco principal: empresa, perfil, unidades, equipe e onboarding.</summary>
public static class ImportPlan
{
    private const string BusinessAddresses = """
        t."CD_ENDERECO" IN (SELECT "CD_ENDERECO" FROM "EMPRESA_ENDERECO"
                            UNION SELECT "CD_ENDERECO" FROM "UNIDADE_OPERACIONAL" WHERE "CD_ENDERECO" IS NOT NULL)
        """;

    public static readonly IReadOnlyList<ImportTable> Tables =
    [
        new("ENDERECO",  BusinessAddresses),
        new("CONTATO",   """t."CD_CONTATO" IN (SELECT "CD_CONTATO" FROM "EMPRESA_CONTATO")"""),
        new("DOCUMENTO", """t."CD_DOCUMENTO" IN (SELECT "CD_DOCUMENTO" FROM "EMPRESA_DOCUMENTO")"""),
        new("EMPRESA"),
        new("EMPRESA_PERFIL"),
        new("UNIDADE_OPERACIONAL"),
        new("EMPRESA_ENDERECO"),
        new("EMPRESA_CONTATO"),
        new("EMPRESA_DOCUMENTO"),
        // Colaborador passa a apontar para o usuário (a pessoa fica no Customer)
        new("COLABORADOR", "", new Dictionary<string, string>
        {
            ["CD_USUARIO"] = """(SELECT u."CD_USUARIO" FROM "USUARIO" u WHERE u."CD_PESSOA" = t."CD_PESSOA" ORDER BY u."CD_USUARIO" LIMIT 1)""",
        }),
        new("COLABORADOR_UNIDADE_OPERACIONAL"),
        new("ONBOARDING_EMPRESA"),
    ];

    /// <summary>Todo colaborador precisa ser usuário (o vínculo novo é pelo CD_USUARIO).</summary>
    public const string PreCheck = """
        SELECT COUNT(*) FROM "COLABORADOR" c WHERE NOT EXISTS (SELECT 1 FROM "USUARIO" u WHERE u."CD_PESSOA" = c."CD_PESSOA")
        """;

    public const string PreCheckMessage = "há colaborador sem usuário no banco principal; corrija antes de importar (todo colaborador é um usuário).";

    /// <summary>Nada a acertar depois da cópia no Business.</summary>
    public static Task AfterImportAsync(AppDbContext db, CancellationToken ct) => Task.CompletedTask;
}
