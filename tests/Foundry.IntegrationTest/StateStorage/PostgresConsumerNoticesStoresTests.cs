using Foundry.UnitTest.StateStorage;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The suite of the notices to the consumers (<see cref="ConsumerNoticesStoresContractTests"/>, linked from
/// Foundry.UnitTest, #560) on a PostgreSQL database of its own for each test, a copy of the one whose schema Atlas applied
/// from the chart's schema project: the same adapter as SQLite, over the database of the instance's state.
/// </summary>
public sealed class PostgresConsumerNoticesStoresTests(PostgresServer postgres) : ConsumerNoticesStoresContractTests, IClassFixture<PostgresServer>, IAsyncLifetime
{
    private string secret = "";
    private string database = "";

    public async ValueTask InitializeAsync()
    {
        database = await postgres.AppliedDatabaseAsync();
        secret = postgres.SecretOf(database);
    }

    /// <summary>Closes the connections the starts of the test left in their pools, so that the server never runs out of them.</summary>
    public async ValueTask DisposeAsync() =>
        await postgres.ExecuteAsync("foundry", "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = '" + database + "'");

    [Fact]
    public async Task The_notices_land_in_the_database_and_no_file_is_written()
    {
        var token = TestContext.Current.CancellationToken;
        await Start().AddAsync(Checkout, Notice(42, DateTimeOffset.UnixEpoch, ("refunds.create", "POST /refunds", ["checkout-service"])), token);

        Assert.Equal("1", (await postgres.ExecuteAsync(database, "SELECT count(*) FROM consumer_notices WHERE team_space = 'checkout-team'")).Trim());
        Assert.False(Directory.Exists(DecisionsDirectory));
    }

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "postgresql",
        ["foundry:storage:postgresql:connection-path"] = secret,
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };
}
