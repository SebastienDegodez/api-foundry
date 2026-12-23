namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>The suite on the files of <c>foundry.decisions.directory</c>, the default mode.</summary>
public sealed class FileStateStoresTests : StateStoresContractTests
{
    protected override Dictionary<string, string?> Settings() => new() { ["foundry:decisions:directory"] = Path.Combine(Folder, "decisions") };

    [Fact]
    public Task Two_replicas_hold_a_proposal_one_after_the_other() => ReplicasHoldAProposalOneAfterTheOther();
}

/// <summary>The suite on a SQLite database whose schema is the one of the chart's schema project.</summary>
public sealed class SqliteStateStoresTests : StateStoresContractTests
{
    private readonly string database;

    public SqliteStateStoresTests()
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
