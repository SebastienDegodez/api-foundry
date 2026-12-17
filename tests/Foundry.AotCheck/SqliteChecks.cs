using Dapper;
using Microsoft.Data.Sqlite;

[module: DapperAot]

namespace Foundry.AotCheck;

/// <summary>
/// A local SQLite file per replica, read and written through Microsoft.Data.Sqlite, with or without Dapper.AOT:
/// a transaction, write-ahead logging, full-text search (FTS5), a filtered query, an update and a sum.
/// </summary>
internal static class SqliteChecks
{
    private const string TeamName = "payments";

    public static async Task WalAndFullText()
    {
        await using var connection = await Open();
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();
        foreach (var (name, team, calls) in new[] { ("order-api", TeamName, 42L), ("payment-api", TeamName, 7L) })
        {
            var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO apis(name, team, calls) VALUES ($name, $team, $calls); "
                + "INSERT INTO apis_search(name, description) VALUES ($name, 'Commandes et paiements');";
            insert.Parameters.AddWithValue("$name", name);
            insert.Parameters.AddWithValue("$team", team);
            insert.Parameters.AddWithValue("$calls", calls);
            await insert.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        var search = connection.CreateCommand();
        search.CommandText = "SELECT count(*) FROM apis_search WHERE apis_search MATCH 'paiem*'";
        Assert.That((long)(await search.ExecuteScalarAsync())! == 2, "full-text search missed a row");
    }

    public static async Task DapperAot()
    {
        await using var connection = await Open();
        // Dapper.AOT does not expand a list of parameter objects into several executions: one call per row.
        foreach (var row in new[] { new ApiRow { Name = "order-api", Team = TeamName, Calls = 42 }, new ApiRow { Name = "payment-api", Team = TeamName, Calls = 7 } })
        {
            await connection.ExecuteAsync("INSERT INTO apis(name, team, calls) VALUES (@Name, @Team, @Calls)", row);
        }

        var rows = (await connection.QueryAsync<ApiRow>(
            "SELECT name AS Name, team AS Team, calls AS Calls FROM apis WHERE team = @team AND calls > @min ORDER BY name",
            new { team = TeamName, min = 10L })).ToList();
        Assert.That(rows.Count == 1 && rows[0].Name == "order-api", "filtered query");
        await connection.ExecuteAsync("UPDATE apis SET calls = calls + 1 WHERE name = @name", new { name = "payment-api" });
        Assert.That(await connection.ExecuteScalarAsync<long>("SELECT sum(calls) FROM apis") == 50, "sum after update");
    }

    private static async Task<SqliteConnection> Open()
    {
        var path = Path.Combine(Path.GetTempPath(), $"aot-sqlite-{Guid.NewGuid():N}.db");
        var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        await connection.OpenAsync();
        var schema = connection.CreateCommand();
        schema.CommandText = "PRAGMA journal_mode=WAL; "
            + "CREATE TABLE apis(id INTEGER PRIMARY KEY, name TEXT NOT NULL, team TEXT NOT NULL, calls INTEGER NOT NULL); "
            + "CREATE VIRTUAL TABLE apis_search USING fts5(name, description);";
        await schema.ExecuteNonQueryAsync();
        return connection;
    }

    internal sealed class ApiRow
    {
        public string Name { get; set; } = "";

        public string Team { get; set; } = "";

        public long Calls { get; set; }
    }
}
