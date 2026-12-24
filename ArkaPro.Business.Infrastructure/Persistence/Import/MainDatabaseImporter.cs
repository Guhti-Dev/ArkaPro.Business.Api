using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ArkaPro.Business.Infrastructure.Persistence.Import;

/// <summary>
/// Uma tabela a copiar do banco principal. As colunas são as do banco daqui (mesmos nomes);
/// <see cref="Expressions"/> troca a origem de alguma coluna (ex.: CD_USUARIO calculado).
/// </summary>
/// <param name="Table">Tabela (mesmo nome nos dois bancos).</param>
/// <param name="Where">Filtro na origem, com o alias "t" para a tabela (vazio = tudo).</param>
public sealed record ImportTable(string Table, string Where = "", IReadOnlyDictionary<string, string>? Expressions = null);

/// <summary>
/// Copia o recorte deste serviço do banco principal (monólito arkapro-api) para o banco daqui,
/// com os MESMOS ids, numa transação. Roda na subida, depois das migrations:
/// <list type="bullet">
/// <item>sem Import__MainConnection: não faz nada (instalação nova);</item>
/// <item>já importado (linha em IMPORTACAO): não faz nada;</item>
/// <item>banco daqui com dados e sem IMPORTACAO: para com erro (não mistura bases).</item>
/// </list>
/// Usa COPY em texto (a representação é a mesma nos dois lados: jsonb, enums em texto, datas).
/// </summary>
public sealed class MainDatabaseImporter
{
    public const string ImportName = "monolito";

    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MainDatabaseImporter> _logger;

    public MainDatabaseImporter(AppDbContext db, IConfiguration configuration, ILogger<MainDatabaseImporter> logger)
    {
        _db            = db;
        _configuration = configuration;
        _logger        = logger;
    }

    /// <param name="tables">Na ordem de inserção (referenciadas antes das que referenciam).</param>
    /// <param name="preCheck">SQL na origem que deve devolver 0; senão a importação para (com <paramref name="preCheckMessage"/>).</param>
    public async Task RunAsync(IReadOnlyList<ImportTable> tables, string? preCheck, string? preCheckMessage, CancellationToken ct)
    {
        var source = _configuration["Import:MainConnection"];
        if (string.IsNullOrWhiteSpace(source))
        {
            _logger.LogInformation("Importação do banco principal desligada (Import__MainConnection vazia).");
            return;
        }
        if (await _db.ImportRuns.AnyAsync(i => i.Name == ImportName, ct))
        {
            _logger.LogInformation("Banco principal já importado antes; nada a fazer.");
            return;
        }

        var target = (NpgsqlConnection)_db.Database.GetDbConnection();
        var openedHere = target.State != System.Data.ConnectionState.Open;
        if (openedHere) await target.OpenAsync(ct);
        await using var src = new NpgsqlConnection(source);
        await src.OpenAsync(ct);
        try
        {
            foreach (var t in tables)
            {
                if (await ScalarAsync(target, null, $"SELECT COUNT(*) FROM \"{t.Table}\"", ct) > 0)
                    throw new InvalidOperationException(
                        $"Importação: a tabela {t.Table} daqui já tem dados e não há registro de importação. " +
                        "Para não misturar bases, nada foi copiado. Esvazie o banco ou registre a importação em IMPORTACAO.");
            }

            if (preCheck is not null && await ScalarAsync(src, null, preCheck, ct) > 0)
                throw new InvalidOperationException($"Importação: {preCheckMessage}");

            await using var tx = await target.BeginTransactionAsync(ct);
            var counts = new Dictionary<string, object>();
            foreach (var t in tables)
            {
                var columns = await ColumnsAsync(target, tx, t.Table, ct);
                var select = string.Join(", ", columns.Select(c =>
                    t.Expressions is not null && t.Expressions.TryGetValue(c, out var expr) ? $"{expr} AS \"{c}\"" : $"t.\"{c}\""));
                var from = $"FROM \"{t.Table}\" t{(string.IsNullOrWhiteSpace(t.Where) ? "" : " WHERE " + t.Where)}";
                var expected = await ScalarAsync(src, null, $"SELECT COUNT(*) {from}", ct);

                using (var reader = await src.BeginTextExportAsync($"COPY (SELECT {select} {from}) TO STDOUT", ct))
                await using (var writer = await target.BeginTextImportAsync(
                                 $"COPY \"{t.Table}\" ({string.Join(", ", columns.Select(c => $"\"{c}\""))}) FROM STDIN", ct))
                {
                    var buffer = new char[64 * 1024];
                    int read;
                    while ((read = await reader.ReadAsync(buffer.AsMemory(), ct)) > 0)
                        await writer.WriteAsync(buffer.AsMemory(0, read), ct);
                }

                var copied = await ScalarAsync(target, tx, $"SELECT COUNT(*) FROM \"{t.Table}\"", ct);
                if (copied != expected)
                    throw new InvalidOperationException($"Importação: {t.Table} esperava {expected} linhas e copiou {copied}.");
                counts[t.Table] = new { origem = expected, destino = copied };
                _logger.LogInformation("Importação: {Table} — {Rows} linhas.", t.Table, copied);
            }

            await using (var cmd = new NpgsqlCommand(
                             "INSERT INTO \"IMPORTACAO\" (\"NOME\", \"DT_IMPORTACAO\", \"CONTAGENS\") VALUES (@n, now(), @c::jsonb)", target, tx))
            {
                cmd.Parameters.AddWithValue("n", ImportName);
                cmd.Parameters.AddWithValue("c", JsonSerializer.Serialize(counts));
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
            _logger.LogWarning("Importação do banco principal concluída: {Tables} tabelas.", tables.Count);
        }
        finally
        {
            if (openedHere) await target.CloseAsync();
        }
    }

    /// <summary>Contagens gravadas na importação (para o /health/details).</summary>
    public async Task<object?> StatusAsync(CancellationToken ct)
    {
        var run = await _db.ImportRuns.AsNoTracking().FirstOrDefaultAsync(i => i.Name == ImportName, ct);
        return run is null ? null : new { run.ImportedAt, contagens = JsonSerializer.Deserialize<JsonElement>(run.Counts) };
    }

    private static async Task<List<string>> ColumnsAsync(NpgsqlConnection conn, NpgsqlTransaction tx, string table, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT column_name FROM information_schema.columns WHERE table_schema = 'public' AND table_name = @t ORDER BY ordinal_position",
            conn, tx);
        cmd.Parameters.AddWithValue("t", table);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var list = new List<string>();
        while (await reader.ReadAsync(ct)) list.Add(reader.GetString(0));
        if (list.Count == 0) throw new InvalidOperationException($"Importação: tabela {table} não existe aqui.");
        return list;
    }

    private static async Task<long> ScalarAsync(NpgsqlConnection conn, NpgsqlTransaction? tx, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn, tx) { CommandTimeout = 300 };
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }
}
