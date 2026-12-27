using Foundry.UnitTest.StateStorage;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The suite of what Foundry follows of an API (<see cref="FollowedApiStoresContractTests"/>, linked from
/// Foundry.UnitTest) on a PostgreSQL database of its own for each test.
/// </summary>
public sealed class PostgresFollowedApiStoresTests(PostgresServer postgres) : FollowedApiStoresContractTests, IClassFixture<PostgresServer>, IAsyncLifetime
{
    private string database = "";

    public async ValueTask InitializeAsync() => database = await postgres.AppliedDatabaseAsync();

    /// <summary>Closes the connections the starts of the test left in their pools, so that the server never runs out of them.</summary>
    public async ValueTask DisposeAsync() =>
        await postgres.ExecuteAsync("foundry", "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = '" + database + "'");

    protected override Task WriteADecisionNobodyReadsAsync() => postgres.ExecuteAsync(database, DecisionNobodyReads);

    protected override Task WriteCountsNobodyReadsAsync() => postgres.ExecuteAsync(database, CountsNobodyReads);

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "postgresql",
        ["foundry:storage:postgresql:connection-path"] = postgres.SecretOf(database),
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };
}
