using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// A SQLite database of a test, its schema the one of the chart's schema project (<c>deploy/helm/foundry/schema</c>),
/// applied by the test in place of the chart's Atlas Job: the file is plain SQL of the desired state.
/// </summary>
internal static class SqliteSchema
{
    public static readonly string File = Path.Combine(AppContext.BaseDirectory, "StateStorage", "schema", "sqlite", "schema.sql");

    /// <summary>A new database file in that folder holding the schema.</summary>
    public static string AppliedIn(string folder) => Created(folder, System.IO.File.ReadAllText(File));

    /// <summary>A new database file in that folder, built by that SQL.</summary>
    public static string Created(string folder, string sql)
    {
        var database = Path.Combine(folder, "state-" + Guid.NewGuid().ToString("N") + ".db");
        Execute(database, sql);
        return database;
    }

    public static void Execute(string database, string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = database, Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
