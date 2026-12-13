using Microsoft.Data.Sqlite;

namespace Foundry.Infrastructure.Stores;

/// <summary>The SQLite database of the instance's state (<c>foundry.storage.mode</c> <c>sqlite</c>).</summary>
public sealed class SqliteStateDatabase
{
    private readonly string connectionString;

    /// <param name="path">The database file, whose schema the chart's schema Job applied.</param>
    public SqliteStateDatabase(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        connectionString = new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite }.ToString();
    }

    /// <summary>A connection open on the database.</summary>
    internal SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }
}
