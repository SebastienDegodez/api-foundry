using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.SpaceCreation;

/// <summary>
/// The team spaces the state of the instance keeps something under (A2.2), <see cref="FileStateSpaces"/> and
/// <see cref="DatabaseStateSpaces"/> on SQLite: whatever store wrote it, so that its identifier is never given to another team.
/// </summary>
public sealed class StateSpacesTest : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-state-spaces-").FullName;

    /// <summary>Every table of the schema laid out by team space, one added later included.</summary>
    public static TheoryData<string> Tables
    {
        get
        {
            var folder = Directory.CreateTempSubdirectory("foundry-state-tables-").FullName;
            try
            {
                return [.. Rows(SqliteSchema.AppliedIn(folder),
                    "SELECT DISTINCT tables.name FROM sqlite_master tables JOIN pragma_table_info(tables.name) columns WHERE tables.type = 'table' AND columns.name = 'team_space'")];
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Tables))]
    public async Task A_row_of_any_table_laid_out_by_team_space_tells_its_space(string table)
    {
        var database = SqliteSchema.AppliedIn(folder);
        var columns = Rows(database, $"SELECT name || '|' || type FROM pragma_table_info('{table}') WHERE \"notnull\" = 1").ConvertAll(column => column.Split('|'));
        SqliteSchema.Execute(database, $"INSERT INTO {table} ({string.Join(", ", columns.Select(column => column[0]))}) VALUES ({string.Join(", ", columns.Select(Value))})");

        var spaces = await new DatabaseStateSpaces(new SqliteStateDatabase(database)).ReadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["checkout"], spaces.Select(space => space.Value));
    }

    [Fact]
    public async Task A_folder_of_any_store_tells_its_space_and_those_of_Foundry_itself_do_not()
    {
        foreach (var name in new[] { "checkout", "livraison", ".catalogue", ".access", "lost+found" })
        {
            Directory.CreateDirectory(Path.Combine(folder, name));
        }

        Assert.Equal(["checkout", "livraison"], (await SpacesOf(folder)).Order(StringComparer.Ordinal));
        Assert.Empty(await SpacesOf(Path.Combine(folder, "missing")));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static async Task<IEnumerable<string>> SpacesOf(string directory) =>
        (await new FileStateSpaces(directory).ReadAsync(TestContext.Current.CancellationToken)).Select(space => space.Value);

    private static string Value(string[] column) => (column[0], column[1]) switch
    {
        ("team_space", _) => "'checkout'",
        (_, "TEXT") => "'1'",
        _ => "1",
    };

    private static List<string> Rows(string database, string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = database, Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read())
        {
            rows.Add(reader.GetString(0));
        }

        return rows;
    }
}
