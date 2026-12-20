using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The keys of the browser session in the database of the instance's state, SQLite or PostgreSQL (PRD of the portal §12):
/// one row of <c>browser_session_keys</c> per key, its XML under its name; a name already kept keeps its first key (the
/// primary key refuses the second).
/// </summary>
internal sealed class DatabaseBrowserSessionKeys(IStateDatabase database) : IBrowserSessionKeyStore
{
    private const string Insert = "INSERT INTO browser_session_keys (name, xml) VALUES (@name, @xml) ON CONFLICT (name) DO NOTHING";
    private const string Select = "SELECT xml FROM browser_session_keys ORDER BY name";

    public IReadOnlyList<string> All()
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = Select;
        using var reader = command.ExecuteReader();
        var keys = new List<string>();
        while (reader.Read())
        {
            keys.Add(reader.GetString(0));
        }

        return keys;
    }

    public void Keep(string name, string xml)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(xml);
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = Insert;
        Parameter(command, "@name", name);
        Parameter(command, "@xml", xml);
        command.ExecuteNonQuery();
    }

    private static void Parameter(System.Data.Common.DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
