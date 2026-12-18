using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.StateStorage;

/// <summary>The suite on the files of <c>foundry.decisions.directory</c>, the default mode.</summary>
public sealed class FileConsumerNoticesStoresTests : ConsumerNoticesStoresContractTests
{
    [Fact]
    public async Task A_line_it_cannot_read_is_skipped_and_the_others_are_read()
    {
        var token = TestContext.Current.CancellationToken;
        await Start().AddAsync(Checkout, Notice(42, DateTimeOffset.UnixEpoch, ("refunds.create", "POST /refunds", ["checkout-service"])), token);
        await File.AppendAllTextAsync(Path.Combine(DecisionsDirectory, Checkout.Value, "consumer-notices.jsonl"), "{ not json\n", token);

        Assert.Single(await Start().NoticesOfAsync(Checkout, token));
    }

    protected override Dictionary<string, string?> Settings() => new() { ["foundry:decisions:directory"] = DecisionsDirectory };
}

/// <summary>The suite on a SQLite database whose schema is the one of the chart's schema project: nothing goes to the decisions directory.</summary>
public sealed class SqliteConsumerNoticesStoresTests : ConsumerNoticesStoresContractTests
{
    private readonly string database;

    public SqliteConsumerNoticesStoresTests()
    {
        database = SqliteSchema.AppliedIn(Folder);
    }

    [Fact]
    public async Task The_notices_write_nothing_in_the_decisions_directory_and_a_row_it_cannot_read_is_skipped()
    {
        var token = TestContext.Current.CancellationToken;
        await Start().AddAsync(Checkout, Notice(42, DateTimeOffset.UnixEpoch, ("refunds.create", "POST /refunds", ["checkout-service"])), token);
        SqliteSchema.Execute(database, "INSERT INTO consumer_notices (team_space, line) VALUES ('checkout-team', '{ not json');");

        Assert.Single(await Start().NoticesOfAsync(Checkout, token));
        Assert.False(Directory.Exists(DecisionsDirectory));
    }

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "sqlite",
        ["foundry:storage:sqlite:path"] = database,
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };
}
