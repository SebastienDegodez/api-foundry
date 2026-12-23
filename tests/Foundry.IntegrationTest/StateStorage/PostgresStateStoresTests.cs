using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The suite of the state of Proposal and decision (<see cref="StateStoresContractTests"/>, linked from Foundry.UnitTest,
/// #618 AC-05, design D8) on a PostgreSQL database of its own for each test, a copy of the one whose schema Atlas applied
/// from the chart's schema project, reached through the file of its connection URI as the chart mounts it. Beside it, what
/// only a database shared by several replicas can show: two replicas deciding the same proposed contract at once keep one
/// decision and refuse the other (design D4).
/// </summary>
public sealed class PostgresStateStoresTests(PostgresServer postgres) : StateStoresContractTests, IClassFixture<PostgresServer>, IAsyncLifetime
{
    private static readonly DateTimeOffset Noon = DateTimeOffset.Parse("2027-01-06T12:00:00Z", CultureInfo.InvariantCulture);
    private static readonly TeamSpaceId Payments = new("payments-team");

    private string database = "";
    private string secret = "";

    public async ValueTask InitializeAsync()
    {
        database = await postgres.AppliedDatabaseAsync();
        secret = postgres.SecretOf(database);
    }

    /// <summary>Closes the connections the starts of the test left in their pools, so that the server never runs out of them.</summary>
    public async ValueTask DisposeAsync() =>
        await postgres.ExecuteAsync("foundry", "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = '" + database + "'");

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "postgresql",
        ["foundry:storage:postgresql:connection-path"] = secret,
        ["foundry:decisions:directory"] = Path.Combine(Folder, "decisions"),
    };

    [Fact]
    public Task Two_replicas_hold_a_proposal_one_after_the_other() => ReplicasHoldAProposalOneAfterTheOther();

    [Fact]
    public async Task Two_replicas_deciding_the_same_proposed_contract_at_once_keep_one_decision_and_refuse_the_other()
    {
        var token = TestContext.Current.CancellationToken;
        var replicaA = Replica();
        var replicaB = Replica();
        foreach (var round in Enumerable.Range(1, 10))
        {
            var flow = "payment-webhooks-" + round.ToString(CultureInfo.InvariantCulture);
            var id = new ProposedContractId(IdOf(flow));
            await replicaA.SaveAsync(Proposed(flow), token);
            var accepted = await replicaA.FindAsync(id, Payments, token);
            var rejected = await replicaB.FindAsync(id, Payments, token);
            Assert.NotNull(accepted);
            Assert.NotNull(rejected);
            accepted.Accept(new DecisionStamp(new Reviewer("Inès"), Noon));
            rejected.Reject(new DecisionReason("legacy"), new DecisionStamp(new Reviewer("Malik"), Noon));

            var refusals = await Task.WhenAll(
                Task.Run(async () => await Record.ExceptionAsync(async () => await replicaA.SaveAsync(accepted, token)), token),
                Task.Run(async () => await Record.ExceptionAsync(async () => await replicaB.SaveAsync(rejected, token)), token));

            Assert.Single(refusals, refusal => refusal is null);
            Assert.Single(refusals, refusal => refusal is ProposalChangedMeanwhileException);
            var kept = await Replica().FindAsync(id, Payments, token);
            Assert.NotNull(kept);
            var view = await ViewOf(kept);
            Assert.Equal(refusals[0] is null ? ("Inès", Decision.Accepted) : ("Malik", Decision.Rejected), (view.DecidedBy, view.State));
        }
    }

    /// <summary>The proposed contracts of one replica: a start of Foundry of its own on the same database.</summary>
    private IProposedContractRepository Replica()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build();
        return new ServiceCollection().AddSingleton(TimeProvider.System).AddStateStorageModule(configuration).BuildServiceProvider()
            .GetRequiredService<IProposedContractRepository>();
    }

    private static ProposedContract Proposed(string flow) => ProposedContract.Propose(new ProposedContractId(IdOf(flow)), Payments,
        new ProposedContractContent(new ProposedFlow(new TrafficFlowName(flow), new ItemName(flow + ".openapi.yaml")),
            new ContractStructure(new ProposedOperations([]), new DocumentText(Document(flow)))), Noon);

    private static string Document(string flow) => "openapi: 3.0.3\ninfo: {title: " + flow + ", version: 1.0.0}\n";

    private static string IdOf(string flow) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Document(flow))));
}
