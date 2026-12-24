using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using ArkaPro.Business.Application.Caching;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Application.Services;
using ArkaPro.Business.Domain.Exceptions;
using ArkaPro.Business.Infrastructure.Persistence;

namespace ArkaPro.Business.Infrastructure.Admin;

/// <summary>
/// Exclusão definitiva de uma empresa, em ordem explícita das folhas para a raiz (não
/// depende de cascata). A empresa está repartida em serviços, cada um com seu banco:
///
/// 1. Monta o ESCOPO aqui em tabelas temporárias (unidades, colaboradores e usuários
///    exclusivos, endereços/contatos/documentos que só esta empresa usa).
/// 2. Na exclusão, pede ao ArkaPro.Order.Api (orçamentos, catálogo, configurações) e ao
///    ArkaPro.Customer.Api (clientes, pessoas e usuários exclusivos) que apaguem a parte deles.
///    Se algum falhar, nada daqui é apagado (dá para tentar de novo: a empresa continua existindo).
/// 3. Apaga as tabelas daqui e faz o commit. Depois: IA, contas no Auth, Financeiro, arquivos do
///    storage (pasta Empresa-{id}/ + chaves antigas) e cache.
///
/// A prévia monta o mesmo escopo, só conta (aqui e nos outros serviços) e desfaz a transação.
/// </summary>
public sealed class BusinessPurgeService : IBusinessPurgeService
{
    // (tabela, rótulo, filtro). Ordem = ordem de exclusão. {{B}} = id da empresa.
    private static readonly (string Table, string Label, string Where)[] Steps =
    [
        // Equipe
        ("COLABORADOR_UNIDADE_OPERACIONAL", "Vínculos colaborador × unidade", """ "CD_UNIDADE_OPERACIONAL" IN (SELECT id FROM p_ou) OR "CD_COLABORADOR" IN (SELECT id FROM p_staff) """),
        ("COLABORADOR",             "Colaboradores",                    """ "CD_COLABORADOR" IN (SELECT id FROM p_staff) """),
        // Empresa
        ("EMPRESA_CONTATO",         "Vínculos empresa × contato",       """ "CD_EMPRESA" = {{B}} """),
        ("EMPRESA_DOCUMENTO",       "Vínculos empresa × documento",     """ "CD_EMPRESA" = {{B}} """),
        ("EMPRESA_ENDERECO",        "Vínculos empresa × endereço",      """ "CD_EMPRESA" = {{B}} """),
        ("EMPRESA_PERFIL",          "Perfil da empresa",                """ "CD_EMPRESA" = {{B}} """),
        ("ONBOARDING_EMPRESA",      "Onboarding da empresa",            """ "CD_EMPRESA" = {{B}} """),
        ("UNIDADE_OPERACIONAL",     "Unidades",                         """ "CD_EMPRESA" = {{B}} """),
        ("EMPRESA",                 "Empresa",                          """ "CD_EMPRESA" = {{B}} """),
        // Registros soltos que só esta empresa usava
        ("ENDERECO",                "Endereços da empresa e das unidades", """ "CD_ENDERECO" IN (SELECT id FROM p_address) """),
        ("CONTATO",                 "Contatos da empresa",              """ "CD_CONTATO" IN (SELECT id FROM p_contact) """),
        ("DOCUMENTO",               "Documentos da empresa (CNPJ/CPF)", """ "CD_DOCUMENTO" IN (SELECT id FROM p_document) """),
    ];

    // Escopo: tabelas temporárias (somem no fim da transação). Ids "exclusivos" =
    // não referenciados por nada que fique no banco.
    private const string ScopeSql = """
        CREATE TEMP TABLE p_ou ON COMMIT DROP AS
            SELECT "CD_UNIDADE_OPERACIONAL" AS id FROM "UNIDADE_OPERACIONAL" WHERE "CD_EMPRESA" = {{B}};
        -- Colaborador só sai se não trabalhar em unidade de outra empresa
        CREATE TEMP TABLE p_staff ON COMMIT DROP AS
            SELECT c."CD_COLABORADOR" AS id, c."CD_USUARIO" AS user_id FROM "COLABORADOR" c
             WHERE EXISTS (SELECT 1 FROM "COLABORADOR_UNIDADE_OPERACIONAL" l
                            WHERE l."CD_COLABORADOR" = c."CD_COLABORADOR" AND l."CD_UNIDADE_OPERACIONAL" IN (SELECT id FROM p_ou))
               AND NOT EXISTS (SELECT 1 FROM "COLABORADOR_UNIDADE_OPERACIONAL" l
                            WHERE l."CD_COLABORADOR" = c."CD_COLABORADOR" AND l."CD_UNIDADE_OPERACIONAL" NOT IN (SELECT id FROM p_ou));
        CREATE TEMP TABLE p_address ON COMMIT DROP AS
            SELECT DISTINCT a.id FROM (
                SELECT "CD_ENDERECO" AS id FROM "EMPRESA_ENDERECO" WHERE "CD_EMPRESA" = {{B}}
                UNION SELECT "CD_ENDERECO" FROM "UNIDADE_OPERACIONAL" WHERE "CD_EMPRESA" = {{B}} AND "CD_ENDERECO" IS NOT NULL) a
             WHERE NOT EXISTS (SELECT 1 FROM "EMPRESA_ENDERECO" r WHERE r."CD_ENDERECO" = a.id AND r."CD_EMPRESA" <> {{B}})
               AND NOT EXISTS (SELECT 1 FROM "UNIDADE_OPERACIONAL" r WHERE r."CD_ENDERECO" = a.id AND r."CD_EMPRESA" <> {{B}});
        CREATE TEMP TABLE p_contact ON COMMIT DROP AS
            SELECT DISTINCT "CD_CONTATO" AS id FROM "EMPRESA_CONTATO" a WHERE "CD_EMPRESA" = {{B}}
               AND NOT EXISTS (SELECT 1 FROM "EMPRESA_CONTATO" r WHERE r."CD_CONTATO" = a."CD_CONTATO" AND r."CD_EMPRESA" <> {{B}});
        CREATE TEMP TABLE p_document ON COMMIT DROP AS
            SELECT DISTINCT "CD_DOCUMENTO" AS id FROM "EMPRESA_DOCUMENTO" a WHERE "CD_EMPRESA" = {{B}}
               AND NOT EXISTS (SELECT 1 FROM "EMPRESA_DOCUMENTO" r WHERE r."CD_DOCUMENTO" = a."CD_DOCUMENTO" AND r."CD_EMPRESA" <> {{B}});
        """;

    // Arquivos gravados nas linhas que vão sair daqui (logo). Os dos outros serviços vêm na resposta deles.
    private const string FilesSql = """
        SELECT "URL_LOGO" FROM "EMPRESA_PERFIL" WHERE "CD_EMPRESA" = {{B}} AND "URL_LOGO" IS NOT NULL
        """;

    private readonly AppDbContext _db;
    private readonly IAiGateway _ai;
    private readonly IStorageService _storage;
    private readonly ICacheInvalidator _invalidator;
    private readonly IAuthAccountsClient _auth;
    private readonly IFinancialClient _financial;
    private readonly ICustomerService _customers;
    private readonly IOrderService _orders;
    private readonly ILogger<BusinessPurgeService> _logger;

    public BusinessPurgeService(AppDbContext db, IAiGateway ai, IStorageService storage, ICacheInvalidator invalidator, IAuthAccountsClient auth,
        IFinancialClient financial, ICustomerService customers, IOrderService orders, ILogger<BusinessPurgeService> logger)
    {
        _financial   = financial;
        _db          = db;
        _ai          = ai;
        _storage     = storage;
        _invalidator = invalidator;
        _auth        = auth;
        _customers   = customers;
        _orders      = orders;
        _logger      = logger;
    }

    public Task<BusinessPurgeReport?> PreviewAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        RunAsync(businessId, execute: false, cancellationToken);

    public Task<BusinessPurgeReport?> PurgeAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        RunAsync(businessId, execute: true, cancellationToken);

    private async Task<BusinessPurgeReport?> RunAsync(Guid businessId, bool execute, CancellationToken ct)
    {
        // Id vai como literal: CREATE TABLE AS não aceita parâmetro. Guid formatado = sem injeção.
        string Sql(string sql) => sql.Replace("{{B}}", $"'{businessId}'::uuid");

        var conn = (NpgsqlConnection)_db.Database.GetDbConnection();
        var openedHere = conn.State != System.Data.ConnectionState.Open;
        if (openedHere) await conn.OpenAsync(ct);
        try
        {
            await using var tx = await conn.BeginTransactionAsync(ct);

            var name = await ScalarAsync<string?>(conn, tx, Sql("""
                SELECT COALESCE(p."NOME", 'Empresa sem nome') FROM "EMPRESA" e
                  LEFT JOIN "EMPRESA_PERFIL" p ON p."CD_EMPRESA" = e."CD_EMPRESA" WHERE e."CD_EMPRESA" = {{B}}
                """), ct);
            if (name is null) return null;

            await ExecAsync(conn, tx, Sql(ScopeSql), ct);

            var unitIds = await ListAsync<Guid>(conn, tx, "SELECT id FROM p_ou", ct);
            var userIds = await ListAsync<Guid>(conn, tx, "SELECT DISTINCT user_id FROM p_staff", ct);
            var stored = await ListAsync<string>(conn, tx, Sql(FilesSql), ct);
            var prefix = $"Empresa-{businessId}/";

            var steps = new List<BusinessPurgeStep>();
            var warnings = new List<string>();
            var request = new PeerPurgeRequest(businessId, unitIds, userIds, execute);

            // Outros serviços primeiro (os dados deles apontam para a empresa daqui)
            foreach (var (service, run) in new (string, Func<Task<PeerPurgeResult>>)[]
                     {
                         ("Orçamentos e catálogo", () => _orders.PurgeAsync(request, ct)),
                         ("Clientes e usuários",   () => _customers.PurgeAsync(request, ct)),
                     })
            {
                try
                {
                    var result = await run();
                    steps.AddRange(result.Steps.Select(st => new BusinessPurgeStep(st.Table, $"{st.Label} ({service.ToLowerInvariant()})", st.Rows)));
                    stored.AddRange(result.FileKeys);
                }
                catch (PeerServiceException ex)
                {
                    if (execute)
                    {
                        // Nada daqui foi apagado: a exclusão pode ser repetida quando o serviço voltar
                        await tx.RollbackAsync(CancellationToken.None);
                        _logger.LogError(ex, "Exclusão da empresa {BusinessId} interrompida: {Service} falhou.", businessId, ex.Service);
                        throw new DomainException($"Exclusão interrompida: {ex.Message} Os dados da empresa continuam aqui; tente de novo.");
                    }
                    warnings.Add($"Não foi possível contar {service.ToLowerInvariant()}: {ex.Message}");
                }
            }

            var legacyKeys = stored.Select(StorageKey).Where(k => k.Length > 0 && !k.StartsWith(prefix, StringComparison.Ordinal)).Distinct().ToList();

            foreach (var (table, label, where) in Steps)
            {
                var rows = execute
                    ? await ExecAsync(conn, tx, Sql($"""DELETE FROM "{table}" WHERE {where}"""), ct)
                    : (int)await ScalarAsync<long>(conn, tx, Sql($"""SELECT COUNT(*) FROM "{table}" WHERE {where}"""), ct);
                steps.Add(new BusinessPurgeStep(table, label, rows));
            }

            if (!execute)
            {
                await tx.RollbackAsync(ct);   // prévia: nada muda
                await AddAiStepsAsync(businessId, execute: false, steps, warnings, ct);
                steps.Add(new BusinessPurgeStep(AuthStepTable, AuthStepLabel, userIds.Count));
                return new BusinessPurgeReport(businessId, name, steps, steps.Sum(s => s.Rows), prefix, legacyKeys, null, warnings);
            }

            await tx.CommitAsync(ct);
            _logger.LogWarning("Empresa {BusinessId} ({Name}) EXCLUÍDA definitivamente: {Rows} linhas.", businessId, name, steps.Sum(s => s.Rows));

            // Depois do commit: dados da IA, contas, financeiro, arquivos e cache. Falha aqui não volta o banco — vira aviso.
            await AddAiStepsAsync(businessId, execute: true, steps, warnings, CancellationToken.None);
            await DeleteAuthAccountsAsync(userIds, steps, warnings);
            await DeleteFinancialAsync(businessId, steps, warnings);
            var filesDeleted = 0;
            try { filesDeleted += await _storage.DeleteByPrefixAsync(prefix, CancellationToken.None); }
            catch (Exception ex) { warnings.Add($"Arquivos da pasta {prefix} não foram apagados: {ex.Message}"); _logger.LogError(ex, "Exclusão de empresa: falha ao apagar {Prefix}.", prefix); }
            foreach (var key in legacyKeys)
            {
                try { await _storage.DeleteAsync(key, CancellationToken.None); filesDeleted++; }
                catch (Exception ex) { warnings.Add($"Arquivo {key} não foi apagado: {ex.Message}"); }
            }

            await _invalidator.BudgetChangedAsync(businessId, CancellationToken.None);
            await _invalidator.ClientChangedAsync(businessId, CancellationToken.None);
            await _invalidator.ServiceImageChangedAsync(businessId, CancellationToken.None);
            await _invalidator.SectionsChangedAsync(businessId, CancellationToken.None);
            foreach (var userId in userIds) await _invalidator.UserProfileChangedAsync(userId, CancellationToken.None);

            return new BusinessPurgeReport(businessId, name, steps, steps.Sum(s => s.Rows), prefix, legacyKeys, filesDeleted, warnings);
        }
        finally
        {
            if (openedHere) await conn.CloseAsync();
        }
    }

    private const string AuthStepTable = "CONTA";
    private const string AuthStepLabel = "Contas de acesso: e-mail, senha e sessões (serviço de autenticação)";

    /// <summary>Contas de acesso no ArkaPro.Auth.Api (outro banco). Fora do ar → aviso, não erro.</summary>
    private async Task DeleteAuthAccountsAsync(IReadOnlyList<Guid> userIds, List<BusinessPurgeStep> steps, List<string> warnings)
    {
        var deleted = 0;
        foreach (var userId in userIds)
        {
            try
            {
                await _auth.DeleteAccountAsync(userId, CancellationToken.None);
                deleted++;
            }
            catch (AuthServiceException ex)
            {
                warnings.Add($"Conta de acesso {userId} não foi excluída no serviço de autenticação: {ex.Message}");
            }
        }
        steps.Add(new BusinessPurgeStep(AuthStepTable, AuthStepLabel, deleted));
    }

    /// <summary>Títulos, movimentações e cadastros no ArkaPro.Financial.Api (outro banco). Fora do ar → aviso.</summary>
    private async Task DeleteFinancialAsync(Guid businessId, List<BusinessPurgeStep> steps, List<string> warnings)
    {
        if (!_financial.Configured) return;
        try
        {
            var rows = await _financial.DeleteBusinessAsync(businessId, CancellationToken.None);
            steps.Add(new BusinessPurgeStep("FINANCEIRO", "Financeiro: contas, títulos e movimentações (serviço financeiro)", rows));
        }
        catch (FinancialServiceException ex)
        {
            warnings.Add($"Dados do Financeiro não foram apagados: {ex.Message}");
            _logger.LogError(ex, "Exclusão de empresa {BusinessId}: falha no Financeiro.", businessId);
        }
    }

    /// <summary>Análises e consumo na API de IA (outro banco). Fora do ar → aviso, não erro.</summary>
    private async Task AddAiStepsAsync(Guid businessId, bool execute, List<BusinessPurgeStep> steps, List<string> warnings, CancellationToken ct)
    {
        try
        {
            var result = await _ai.PurgeBusinessAsync(businessId, execute, ct);
            steps.AddRange(result.Tables.Select(t => new BusinessPurgeStep(t.Table, $"{t.Label} (serviço de IA)", t.Rows)));
        }
        catch (Exception ex) when (ex is AiServiceException or DomainException)
        {
            warnings.Add(execute
                ? $"Dados de IA (análises e consumo) não foram apagados: {ex.Message}"
                : $"Não foi possível contar os dados de IA: {ex.Message}");
            _logger.LogError(ex, "Exclusão de empresa {BusinessId}: falha na API de IA.", businessId);
        }
    }

    /// <summary>Key do storage a partir do valor gravado (key atual ou URL completa antiga).</summary>
    private static string StorageKey(string stored)
    {
        var logo = BusinessLogoKey.Normalize(stored);
        if (logo.Length > 0 || !stored.StartsWith("http", StringComparison.Ordinal)) return logo.Length > 0 ? logo : stored;
        var idx = stored.IndexOf("Empresa-", StringComparison.Ordinal);
        return idx >= 0 ? stored[idx..] : string.Empty;   // URL externa (ex.: foto do Google): não é nossa
    }

    private static async Task<int> ExecAsync(NpgsqlConnection conn, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn, (NpgsqlTransaction)tx) { CommandTimeout = 120 };
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task<T?> ScalarAsync<T>(NpgsqlConnection conn, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn, (NpgsqlTransaction)tx);
        var value = await cmd.ExecuteScalarAsync(ct);
        return value is null or DBNull ? default : (T)value;
    }

    private static async Task<List<T>> ListAsync<T>(NpgsqlConnection conn, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn, (NpgsqlTransaction)tx);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var list = new List<T>();
        while (await reader.ReadAsync(ct)) list.Add(reader.GetFieldValue<T>(0));
        return list;
    }
}
