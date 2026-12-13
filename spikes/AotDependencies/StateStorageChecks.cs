using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace AotDependencies;

/// <summary>
/// The SQLite adapters of the state, natively (#617): the chart's schema applied to a new database, then a proposal and a
/// decision written and read back through Foundry's own adapters, whose commands and rows Dapper.AOT maps at build time.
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
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(folder, recursive: true);
        }

        return Task.CompletedTask;
    }
}
