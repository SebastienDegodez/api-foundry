using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.StateStorage;

/// <summary>The suite on the files of <c>foundry.decisions.directory</c>, the default mode.</summary>
public sealed class FileContributionStoresTests : ContributionStoresContractTests
{
    protected override Dictionary<string, string?> Settings() => new() { ["foundry:decisions:directory"] = DecisionsDirectory };
}

/// <summary>The suite on a SQLite database whose schema is the one of the chart's schema project.</summary>
public sealed class SqliteContributionStoresTests : ContributionStoresContractTests
{
    private readonly string database;

    public SqliteContributionStoresTests() => database = SqliteSchema.AppliedIn(Folder);

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "sqlite",
        ["foundry:storage:sqlite:path"] = database,
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };
}
