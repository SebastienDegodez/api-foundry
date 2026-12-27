using Foundry.UnitTest.ProposalAdapters;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.StateStorage;

/// <summary>The suite on the files of <c>foundry.decisions.directory</c>, the default mode.</summary>
public sealed class FileCatalogueStoresTests : CatalogueStoresContractTests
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

/// <summary>
/// The suite on a SQLite database whose schema is the one of the chart's schema project; one replica writes it, so the
/// projection is never locked through the decisions directory.
/// </summary>
public sealed class SqliteCatalogueStoresTests : CatalogueStoresContractTests
{
    private readonly string database;

    public SqliteCatalogueStoresTests()
    {
        database = SqliteSchema.AppliedIn(Folder);
    }

    [Fact]
    public async Task The_catalogue_its_projection_lock_and_the_counts_write_nothing_in_the_decisions_directory()
    {
        var stores = Start();

        await stores.Projection.AloneAsync(ct => stores.Catalogue.WriteAsync(InternalCatalogue.Of([], DateTimeOffset.UnixEpoch), ct), TestContext.Current.CancellationToken);
        await stores.Operations.WriteAsync(ApiIdentity.Of("acme-payments", "2.3.0"), new CatalogueOperationDescription([]), NoCount, [], TestContext.Current.CancellationToken);
        await stores.Sums.WriteAsync(new TeamSpaceId("payments-team"), SummedTrafficCounts.Of(DateTimeOffset.UnixEpoch, RetentionPeriod.OfDays(7), TrafficSum.None()), TestContext.Current.CancellationToken);

        Assert.False(Directory.Exists(DecisionsDirectory));
    }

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
