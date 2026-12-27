using System.Globalization;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.StateStorage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ContractChange = Foundry.Domain.Proposal.ContractChange;
using PullRequestState = Foundry.Domain.Proposal.PullRequestState;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The suite of the stores beside the decision journal (<see cref="StoresContractTests"/>, linked from Foundry.UnitTest,
/// #618 AC-05, design D8) on a PostgreSQL database of its own for each test, a copy of the one whose schema Atlas applied
/// from the chart's schema project, reached through the file of its connection URI as the chart mounts it. Beside it, what
/// only a database shared by several replicas can show: the rows land in the database and no file is written, two
/// replicas settling the same pull request at once keep one settlement, and two replicas replacing the audits of one team
/// space at once lose neither (design D4).
/// </summary>
public sealed class PostgresStoresTests(PostgresServer postgres) : StoresContractTests, IClassFixture<PostgresServer>, IAsyncLifetime
{
    /// <summary>The rounds of a race between two replicas: enough that their transactions overlap.</summary>
    private const int Rounds = 30;

    private readonly List<ServiceProvider> replicas = [];
    private string database = "";
    private string secret = "";

    public async ValueTask InitializeAsync()
    {
        database = await postgres.AppliedDatabaseAsync();
        secret = postgres.SecretOf(database);
    }

    /// <summary>
    /// Stops the replicas of the test, then closes the connections the starts of the suite left in their pools, so that the
    /// server never runs out of them.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        foreach (var replica in replicas)
        {
            await replica.DisposeAsync();
        }

        await postgres.ExecuteAsync("foundry", "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = '" + database + "'");
    }

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "postgresql",
        ["foundry:storage:postgresql:connection-path"] = secret,
        ["foundry:decisions:directory"] = Path.Combine(Folder, "decisions"),
    };

    [Fact]
    public async Task In_postgresql_mode_the_stores_beside_the_decisions_keep_one_row_each_in_the_database_and_write_no_file()
    {
        var token = TestContext.Current.CancellationToken;
        var replica = Replica();
        await replica.GetRequiredService<IContractChangeJournalGateway>().RecordAsync(Payments,
            new ContractChangeDelivered(new ChangedContract(ContractChange.Correction, new DocumentPath("apis/acme-payments.yaml")),
                new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(Address("482")), new DecisionStamp(new Reviewer("Inès"), Noon))), token);
        await replica.GetRequiredService<IDeliveredExamplesJournalGateway>().RecordAsync(Payments, Opened("remboursement-partiel-25-eur", "482", Noon), token);
        await replica.GetRequiredService<IMicrocksReadingStoreGateway>().WriteAsync(Payments, new MicrocksReading(Noon, []), token);
        await replica.GetRequiredService<IPathDecisionJournalGateway>().RecordAsync(Payments,
            new PathPatternDecided(new PathConfirmation(PathPattern.Parse("/payments/{id}", NamingOrigin.Person())), new PathDecisionStamp(new Decider("Inès"), Noon)), token);
        await replica.GetRequiredService<IContractAuditsGateway>().ReplaceAsync(Payments, SourceKind.Git, null, [Audited(SourceKind.Git, "acme-payments.yaml")], token);

        Assert.Equal("1,1,1,1,1", await postgres.ExecuteAsync(database,
            "SELECT concat_ws(',', (SELECT count(*) FROM contract_changes), (SELECT count(*) FROM delivered_examples), "
            + "(SELECT count(*) FROM microcks_readings), (SELECT count(*) FROM path_decisions), (SELECT count(*) FROM contract_audits))"));
        Assert.Empty(Directory.Exists(Path.Combine(Folder, "decisions")) ? Directory.EnumerateFileSystemEntries(Path.Combine(Folder, "decisions"), "*", SearchOption.AllDirectories) : []);
    }

    [Fact]
    public async Task A_row_of_the_delivered_examples_no_version_wrote_leaves_the_others_and_tells_the_journal_is_read_in_part()
    {
        var token = TestContext.Current.CancellationToken;
        var journal = Replica().GetRequiredService<IDeliveredExamplesJournalGateway>();
        await journal.RecordAsync(Payments, Opened("remboursement-partiel-25-eur", "482", Noon), token);
        Assert.True((await journal.JournalAsync(Payments, token)).ReadWhole);

        await postgres.ExecuteAsync(database, "INSERT INTO delivered_examples (team_space, line) VALUES ('payments-team', '{\"line\":\"a-later-line\"}')");

        var read = await journal.JournalAsync(Payments, token);
        Assert.Single(read.Entries());
        Assert.False(read.ReadWhole);
    }

    [Fact]
    public async Task Two_replicas_settling_the_same_pull_request_at_once_keep_one_settlement()
    {
        var token = TestContext.Current.CancellationToken;
        var replicaA = Replica().GetRequiredService<IDeliveredExamplesJournalGateway>();
        var replicaB = Replica().GetRequiredService<IDeliveredExamplesJournalGateway>();
        foreach (var round in Enumerable.Range(1, Rounds))
        {
            var number = (500 + round).ToString(CultureInfo.InvariantCulture);
            await replicaA.RecordAsync(Payments, Opened("remboursement-partiel-25-eur", number, Noon), token);

            var settled = await Task.WhenAll(
                Task.Run(async () => await replicaA.SettleAsync(Payments, Settled(number, PullRequestState.Merged, Noon.AddHours(1)), token), token),
                Task.Run(async () => await replicaB.SettleAsync(Payments, Settled(number, PullRequestState.Closed, Noon.AddHours(1)), token), token));

            Assert.Single(settled, kept => kept);
            var state = (await Replica().GetRequiredService<IDeliveredExamplesJournalGateway>().JournalAsync(Payments, token)).Entries()[^1].State;
            Assert.Equal(settled[0] ? PullRequestState.Merged : PullRequestState.Closed, state);
        }
    }

    [Fact]
    public async Task Two_replicas_replacing_the_audits_of_one_team_space_at_once_lose_neither()
    {
        var token = TestContext.Current.CancellationToken;
        var replicaA = Replica().GetRequiredService<IContractAuditsGateway>();
        var replicaB = Replica().GetRequiredService<IContractAuditsGateway>();
        foreach (var round in Enumerable.Range(1, Rounds))
        {
            var git = "acme-payments-" + round.ToString(CultureInfo.InvariantCulture) + ".yaml";
            var microcks = "Acme Payments-" + round.ToString(CultureInfo.InvariantCulture) + ".yaml";

            await Task.WhenAll(
                Task.Run(async () => await replicaA.ReplaceAsync(Payments, SourceKind.Git, null, [Audited(SourceKind.Git, git)], token), token),
                Task.Run(async () => await replicaB.ReplaceAsync(Payments, SourceKind.Microcks, null, [Audited(SourceKind.Microcks, microcks)], token), token));

            var keys = (await Replica().GetRequiredService<IContractAuditsGateway>().KeptAsync(Payments, token)).Audits.Select(audit => audit.Key());
            Assert.Equal(["git:" + git, "microcks:" + microcks], keys.Order(StringComparer.Ordinal));
        }
    }

    /// <summary>The stores of one replica: a start of Foundry of its own on the same database.</summary>
    private ServiceProvider Replica()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build();
        var replica = new ServiceCollection().AddStoresModule(configuration).BuildServiceProvider();
        replicas.Add(replica);
        return replica;
    }

    private static string Address(string number) => "https://github.com/paiements/acme-payments/pull/" + number;
}
