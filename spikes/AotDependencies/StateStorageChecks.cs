using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace AotDependencies;

/// <summary>
/// The SQLite adapters of the state, natively (#617): the chart's schema applied to a new database, then a proposal, a
/// proposed contract and a decision written, read back and listed, the proposal forgotten, through Foundry's own adapters,
/// whose commands and rows Dapper.AOT maps at build time.
/// </summary>
internal static class StateStorageChecks
{
    public static Task Run(string root)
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
            new SqliteProposalStore(database).Save(proposal);
            var kept = new SqliteProposalStore(database).Find(new ProposalId("proposal-1"), team);
            Assert.That(kept is not null && kept.PendingCount() == 1, "the SQLite store did not give the proposal back");
            var decided = new ProposalItemDecided(new DecidedItem(new ProposalId("proposal-1"), new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal"))),
                new Ruling(Verdict.Accepted(), new DecisionStamp(new Reviewer("Inès"), DateTimeOffset.UnixEpoch)));
            new SqliteDecisionJournal(database).Record(team, decided);
            Assert.That(new SqliteDecisionJournal(database).Decisions(team).SequenceEqual([decided]), "the SQLite journal did not give the decision back");
            var document = "openapi: 3.0.3\ninfo: {title: payment-webhooks, version: 1.0.0}\n";
            var id = new ProposedContractId(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(document))));
            new SqliteProposedContractStore(database).Save(ProposedContract.Propose(id, team,
                new ProposedContractContent(new ProposedFlow(new TrafficFlowName("payment-webhooks"), new ItemName("payment-webhooks.openapi.yaml")),
                    new ContractStructure(new ProposedOperations([]), new DocumentText(document))), DateTimeOffset.UnixEpoch));
            var contracts = new SqliteProposedContractStore(database);
            Assert.That(contracts.Find(id, team) is not null && contracts.AllIn(team).Count == 1 && contracts.TeamSpaces().SequenceEqual([team]),
                "the SQLite store did not give the proposed contract back");
            var proposals = new SqliteProposalStore(database);
            Assert.That(proposals.TeamSpaces().SequenceEqual([team]) && proposals.AllIn(team).Count == 1, "the SQLite store did not list the proposal");
            proposals.ForgetSubmittedBefore(team, DateTimeOffset.MaxValue);
            Assert.That(proposals.AllIn(team).Count == 0, "the SQLite store did not forget the proposal");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(folder, recursive: true);
        }

        return Task.CompletedTask;
    }
}
