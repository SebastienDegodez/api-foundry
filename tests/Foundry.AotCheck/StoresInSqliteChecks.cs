using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;
using ContractChange = Foundry.Domain.Proposal.ContractChange;

namespace Foundry.AotCheck;

/// <summary>
/// The SQLite adapters of the stores beside the decision journal, natively (#617): the chart's schema applied to a new
/// database, then a contract change, a delivered example and its settlement (refused the second time), a reading of
/// Microcks, a path decision and an audit written and read back through Foundry's own adapters, whose commands and rows
/// Dapper.AOT maps at build time.
/// </summary>
internal static class StoresInSqliteChecks
{
    public static async Task<Task> Run(string root)
    {
        var folder = Directory.CreateTempSubdirectory("foundry-sqlite-stores-").FullName;
        try
        {
            var path = Path.Combine(folder, "foundry.db");
            using (var connection = new SqliteConnection("Data Source=" + path + ";Pooling=False"))
            {
                await connection.OpenAsync();
                using var schema = connection.CreateCommand();
                schema.CommandText = Repository.Read(root, "deploy/helm/foundry/schema/sqlite/schema.sql");
                await schema.ExecuteNonQueryAsync();
            }

            var database = new SqliteStateDatabase(path);
            var team = new TeamSpaceId("payments-team");
            var address = "https://github.com/paiements/acme-payments/pull/482";
            var stamp = new DecisionStamp(new Reviewer("Inès"), DateTimeOffset.UnixEpoch);

            var change = new ContractChangeDelivered(new ChangedContract(ContractChange.Correction, new DocumentPath("apis/acme-payments.yaml")),
                new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(address), stamp));
            await new SqliteContractChangeJournal(database).RecordAsync(team, change, CheckToken.Token);
            Assert.That((await new SqliteContractChangeJournal(database).DeliveriesAsync(team, CheckToken.Token)).SequenceEqual([change]), "the SQLite journal did not give the contract change back");

            var subject = new ExampleSubject(ApiIdentity.Of("acme-payments", "2.3.0"), new ReviewItemKey(new OperationKey("refunds.create"), new ItemName("nominal")));
            var examples = new SqliteDeliveredExamplesJournal(database);
            await examples.RecordAsync(team, new ExamplePullRequestOpened(
                new DeliveredExample(subject, new ExampleReview(new ExampleProduction("traffic", new ValueOrigins(new[] { OriginKind.Traffic }.ToValueList())), new Reviewer("Inès"))),
                new PullRequestOpening(new PullRequestLocation(
                    new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "paiements/acme-payments", "main"), new BranchName("foundry/examples")),
                    new Uri(address), new PullRequestPin("482", new MergeCommit("4f2a9c1"))), DateTimeOffset.UnixEpoch)), CheckToken.Token);
            var settled = new PullRequestSettled(new PullRequestAddress(address), new PullRequestSettlement(PullRequestState.Merged, DateTimeOffset.UnixEpoch));
            Assert.That(await examples.SettleAsync(team, settled, CheckToken.Token) && !await examples.SettleAsync(team, settled, CheckToken.Token), "the SQLite journal did not keep one settlement of the pull request");
            Assert.That((await examples.JournalAsync(team, CheckToken.Token)).Entries() is [{ State: PullRequestState.Merged }] && (await examples.TeamSpacesAsync(CheckToken.Token)).SequenceEqual([team]),
                "the SQLite journal did not give the delivered example back");

            var readings = new SqliteMicrocksReadings(database);
            await readings.WriteAsync(team, new MicrocksReading(DateTimeOffset.UnixEpoch, [new ExampleReading(subject, new ExampleInMicrocks(new ImportState(MicrocksImport.Imported, null), null))]), CheckToken.Token);
            await readings.WriteAsync(team, new MicrocksReading(DateTimeOffset.UnixEpoch.AddMinutes(1), []), CheckToken.Token);
            Assert.That(await readings.ReadAsync(team, CheckToken.Token) is { Examples.Count: 0 } read && read.ReadAt == DateTimeOffset.UnixEpoch.AddMinutes(1),
                "the SQLite store did not replace the reading of Microcks");

            var decided = new PathPatternDecided(new PathConfirmation(PathPattern.Parse("/payments/{paymentId}", NamingOrigin.Person())),
                new PathDecisionStamp(new Decider("Inès"), DateTimeOffset.UnixEpoch));
            await new SqlitePathDecisionJournal(database).RecordAsync(team, decided, CheckToken.Token);
            Assert.That(await new SqlitePathDecisionJournal(database).DecisionsAsync(team, CheckToken.Token) is [{ Decision: PathConfirmation confirmed }] && confirmed.Pattern.Text() == "/payments/{paymentId}",
                "the SQLite journal did not give the path decision back");

            var outline = new YamlContractOutlines().Outline("openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: '2.3.0'\npaths:\n  /payments:\n"
                + "    post:\n      responses:\n        '201':\n          description: Created\n");
            var audited = new ContractAudited(new ContractAudit(new AuditedContract(outline.Api, new ContractOrigin(SourceKind.Git, "acme-payments.yaml")),
                Ruleset.Foundry().Audit(outline)), DateTimeOffset.UnixEpoch);
            var repository = new RepositoryName(Forge.GitHub, "paiements/acme-payments");
            await new SqliteContractAudits(database).ReplaceAsync(team, SourceKind.Git, repository, [audited], CheckToken.Token);
            Assert.That(await new SqliteContractAudits(database).KeptAsync(team, CheckToken.Token) is { Audits: [var kept], ReadFrom: var from } && kept == audited && from == repository,
                "the SQLite store did not give the audit back");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(folder, recursive: true);
        }

        return Task.CompletedTask;
    }
}
