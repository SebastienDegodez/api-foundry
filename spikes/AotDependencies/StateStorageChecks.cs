using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using DocumentText = Foundry.Domain.Proposal.DocumentText;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace AotDependencies;

/// <summary>
/// The SQLite adapters of the state, natively (#617): the chart's schema applied to a new database, then a proposal, a
/// proposed contract and a decision written, read back and listed, the proposal forgotten, then the catalogue, the
/// operations of an API, the traffic counts and a divergence decision written and read back, through Foundry's own adapters,
/// whose commands and rows Dapper.AOT maps at build time.
/// </summary>
internal static class StateStorageChecks
{
    public static async Task Run(string root)
    {
        var folder = Directory.CreateTempSubdirectory("foundry-sqlite-state-").FullName;
        try
        {
            var path = Path.Combine(folder, "foundry.db");
            using (var connection = new SqliteConnection("Data Source=" + path + ";Pooling=False"))
            {
                connection.Open();
                using var schema = connection.CreateCommand();
                schema.CommandText = Repository.Read(root, "deploy/helm/foundry/schema/sqlite/schema.sql");
                schema.ExecuteNonQuery();
            }

            var database = new SqliteStateDatabase(path);
            var team = new TeamSpaceId("payments-team");
            var proposal = Foundry.Domain.Proposal.Proposal.Submit(new ProposalId("proposal-1"), team,
                new ProposedContent(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                    new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]), new CoverageReport([])),
                [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Provenance("nominal"))]);
            await new SqliteProposalStore(database).SaveAsync(proposal, SpikeToken.Token);
            var kept = await new SqliteProposalStore(database).FindAsync(new ProposalId("proposal-1"), team, SpikeToken.Token);
            Assert.That(kept is not null && kept.PendingCount() == 1, "the SQLite store did not give the proposal back");
            var decided = new ProposalItemDecided(new DecidedItem(new ProposalId("proposal-1"), new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal"))),
                new Ruling(Verdict.Accepted(), new DecisionStamp(new Reviewer("Inès"), DateTimeOffset.UnixEpoch)));
            await new SqliteDecisionJournal(database).RecordAsync(team, decided, SpikeToken.Token);
            Assert.That((await new SqliteDecisionJournal(database).DecisionsAsync(team, SpikeToken.Token)).SequenceEqual([decided]), "the SQLite journal did not give the decision back");
            var document = "openapi: 3.0.3\ninfo: {title: payment-webhooks, version: 1.0.0}\n";
            var id = new ProposedContractId(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(document))));
            await new SqliteProposedContractStore(database).SaveAsync(ProposedContract.Propose(id, team,
                new ProposedContractContent(new ProposedFlow(new TrafficFlowName("payment-webhooks"), new ItemName("payment-webhooks.openapi.yaml")),
                    new ContractStructure(new ProposedOperations([]), new DocumentText(document))), DateTimeOffset.UnixEpoch), SpikeToken.Token);
            var contracts = new SqliteProposedContractStore(database);
            Assert.That(await contracts.FindAsync(id, team, SpikeToken.Token) is not null && (await contracts.AllInAsync(team, SpikeToken.Token)).Count == 1 && (await contracts.TeamSpacesAsync(SpikeToken.Token)).SequenceEqual([team]),
                "the SQLite store did not give the proposed contract back");
            var proposals = new SqliteProposalStore(database);
            Assert.That((await proposals.TeamSpacesAsync(SpikeToken.Token)).SequenceEqual([team]) && (await proposals.AllInAsync(team, SpikeToken.Token)).Count == 1, "the SQLite store did not list the proposal");
            await proposals.ForgetSubmittedBeforeAsync(team, DateTimeOffset.MaxValue, SpikeToken.Token);
            Assert.That((await proposals.AllInAsync(team, SpikeToken.Token)).Count == 0, "the SQLite store did not forget the proposal");
            await CatalogueAndCountsAsync(database, team);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>The catalogue, the operations of an API, the counts of a replica, their sum and a divergence decision, written and read back.</summary>
    private static async Task CatalogueAndCountsAsync(SqliteStateDatabase database, TeamSpaceId team)
    {
        var api = ApiIdentity.Of("acme-payments", "2.3.0");
        var catalogue = new SqliteCatalogueStore(database);
        await catalogue.WriteAsync(InternalCatalogue.Of([new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([team]), new ImportDate(null)))],
            DateTimeOffset.UnixEpoch), CancellationToken.None);
        Assert.That(await catalogue.ReadAsync(CancellationToken.None) is { } read && read.Entries.Count() == 1
            && await new SqliteCatalogueStore(database).ReadAsync(CancellationToken.None) is { } again && again.Entries.Count() == 1,
            "the SQLite store did not give the catalogue back");
        var operations = new SqliteApiOperationsStore(database);
        var request = new RequestOfExample(new ExampleOfOperation(new OperationKey("POST /refunds"), "remboursement-nominal"), new Foundry.Domain.Catalogue.ExampleRequest(
            new ExampleTarget("POST", new RequestAddress("/refunds", string.Empty)),
            new ExampleMessage([new RequestHeader("Content-Type", "application/json")], "{\"amount\":4990}")));
        await operations.WriteAsync(api, new CatalogueOperationDescription([new CatalogueOperation("POST /refunds", "refunds.create", null, [])]),
            new OperationsTraffic(DateTimeOffset.UnixEpoch, [new OperationTraffic("POST /refunds", 3, [])]), ExampleRequests.Of([request]), CancellationToken.None);
        Assert.That((await operations.ReadAsync(api, CancellationToken.None))?.Operations.Count == 1
            && (await operations.TrafficOfAsync(api, CancellationToken.None))?.Operations.Count == 1
            && (await operations.RequestsOfAsync(api, CancellationToken.None)).All.SequenceEqual([request]),
            "the SQLite store did not give the operations, their traffic and the requests of the reviewed examples back");
        var hour = new DateTimeOffset(2027, 1, 6, 9, 0, 0, TimeSpan.Zero);
        var refunds = new OperationKey("POST /refunds");
        var counted = ReplicaTrafficCounts.Recall(team, new ReplicaId("replica-1"), new CountedReceptions(
            new CountedPeriod(new CountingSince(hour), hour.AddMinutes(10)),
            HourlyCounts.Of([KeyValuePair.Create(new ApiHour(api, CountedHour.Of(hour)),
                ApiTrafficCounts.Of([KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(refunds), new CallCount(3))]))])));
        var counts = new SqliteReplicaTrafficCounts(database);
        await counts.SaveAsync(counted, SpikeToken.Token);
        Assert.That(await counts.FindAsync(team, new ReplicaId("replica-1"), SpikeToken.Token) is not null && (await counts.AllInAsync(team, SpikeToken.Token)).Count == 1 && (await counts.TeamSpacesAsync(SpikeToken.Token)).Count == 1,
            "the SQLite store did not give the counts back");
        var sum = SummedTrafficCounts.Of(hour, RetentionPeriod.OfDays(7), counted.AddTo(TrafficSum.None(), hour.AddDays(-7)));
        var sums = new SqliteSummedTrafficCounts(database);
        await sums.WriteAsync(team, sum, SpikeToken.Token);
        Assert.That(await sums.ReadAsync(team, SpikeToken.Token) == sum, "the SQLite store did not give the sum back");
        await counts.RemoveAsync(counted, SpikeToken.Token);
        Assert.That((await counts.AllInAsync(team, SpikeToken.Token)).Count == 0, "the SQLite store did not remove the counts");
        var decided = new DivergenceDecided(
            new DivergenceVerdict(new DivergenceSubject(api, new DivergencePoint(refunds, new DivergenceKey(
                new DivergencePlace("request", new DivergenceField(DivergenceLocation.Body, new FieldPath(["note"]))), DivergenceRule.FieldNotDeclared))),
                DivergenceChoice.RuleIgnored),
            new DivergenceStamp(new Decider("Inès"), hour));
        var journal = new SqliteDivergenceDecisionJournal(database);
        Assert.That(await journal.RecordAsync(team, decided, 10, held => held.Count == 0, SpikeToken.Token) && !await journal.RecordAsync(team, decided, 10, held => held.Count == 0, SpikeToken.Token)
            && (await journal.DecisionsAsync(team, 10, SpikeToken.Token)).SequenceEqual([decided]), "the SQLite journal did not keep the divergence decision once");
    }
}
