using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.StateStorage;

/// <summary>The suite on the files of <c>foundry.decisions.directory</c>, the default mode.</summary>
public sealed class FileFollowedApiStoresTests : FollowedApiStoresContractTests
{
    protected override Dictionary<string, string?> Settings() => new() { ["foundry:decisions:directory"] = DecisionsDirectory };

    protected override Task WriteADecisionNobodyReadsAsync() =>
        File.WriteAllTextAsync(Path.Combine(DecisionsDirectory, "payments-team", "divergence-decisions.jsonl"), "{ torn\n", TestContext.Current.CancellationToken);

    protected override Task WriteCountsNobodyReadsAsync()
    {
        var counts = Directory.CreateDirectory(Path.Combine(DecisionsDirectory, "payments-team", "traffic-counts"));
        return File.WriteAllTextAsync(Path.Combine(counts.FullName, "replica-1.json"), "{ torn", TestContext.Current.CancellationToken);
    }
}

/// <summary>The suite on a SQLite database whose schema is the one of the chart's schema project.</summary>
public sealed class SqliteFollowedApiStoresTests : FollowedApiStoresContractTests
{
    private readonly string database;

    public SqliteFollowedApiStoresTests() => database = SqliteSchema.AppliedIn(Folder);

    protected override Task WriteADecisionNobodyReadsAsync()
    {
        SqliteSchema.Execute(database, DecisionNobodyReads);
        return Task.CompletedTask;
    }

    protected override Task WriteCountsNobodyReadsAsync()
    {
        SqliteSchema.Execute(database, CountsNobodyReads);
        return Task.CompletedTask;
    }

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "sqlite",
        ["foundry:storage:sqlite:path"] = database,
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };
}
