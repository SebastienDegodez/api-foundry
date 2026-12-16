using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.StateStorage;

/// <summary>The suite on the files of <c>foundry.decisions.directory</c>, the default mode.</summary>
public sealed class FileStoresTests : StoresContractTests
{
    protected override Dictionary<string, string?> Settings() => new() { ["foundry:decisions:directory"] = Path.Combine(Folder, "decisions") };
}

/// <summary>The suite on a SQLite database whose schema is the one of the chart's schema project.</summary>
public sealed class SqliteStoresTests : StoresContractTests
{
    private readonly string database;

    public SqliteStoresTests()
    {
        database = SqliteSchema.AppliedIn(Folder);
    }

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "sqlite",
        ["foundry:storage:sqlite:path"] = database,
        ["foundry:decisions:directory"] = Path.Combine(Folder, "decisions"),
    };
}
