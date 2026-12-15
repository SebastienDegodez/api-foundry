using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The shared suite of the state of Proposal and decision (StateStoresContractTests, linked from Foundry.UnitTest) on the
/// PostgreSQL database (#618, AC-05: the three modes read the same): the proposals, the proposed contracts and the decision
/// journal built as a start in <c>postgresql</c> mode builds them, each test on a database of its own whose schema Atlas
/// applied from the chart's schema project, reached through the file of its connection string.
/// </summary>
public sealed class PostgresStateStoresTests(PostgresServer server) : StateStoresContractTests, IClassFixture<PostgresServer>, IAsyncLifetime
{
    private string? secret;

    public async ValueTask InitializeAsync() => secret = server.SecretOf(await server.AppliedDatabaseAsync());

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "postgresql",
        ["foundry:storage:postgresql:connection-path"] = secret,
        ["foundry:decisions:directory"] = Path.Combine(Folder, "decisions"),
    };
}
