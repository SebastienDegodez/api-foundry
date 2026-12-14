using Foundry.Application.Design;
using Foundry.Application.FirstLaunch;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Data.Sqlite;

namespace AotDependencies;

/// <summary>
/// The SQLite adapters of the team context and the AI, natively (#617): the chart's schema applied to a new database,
/// then a confirmation and a discard of the team memory (the discard measured and added in a transaction), a discard
/// through the asynchronous twins, two first launches (one asynchronous), AI calls and AI outputs written and read back
/// through both twins of Foundry's own adapters, whose commands and rows Dapper.AOT maps at build time.
/// </summary>
internal static class TeamContextInSqliteChecks
{
    public static async Task Run(string root)
    {
        var folder = Directory.CreateTempSubdirectory("foundry-sqlite-team-context-").FullName;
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

            var memory = new SqliteMemoryJournal(database);
            var eur = LearnedValue.Named("currency", "EUR")!;
            memory.Record(team, MemoryEntry.Confirmed(eur, "p-1"), "Inès");
            memory.Record(team, MemoryEntry.Discarded(LearnedValue.Named("currency", "GBP")!), "Inès");
            Assert.That(memory.Memory(team).Entries is [{ Verdict: MemoryVerdict.Discarded }, { Verdict: MemoryVerdict.Confirmed } confirmed] && confirmed.Value == eur,
                "the SQLite journal did not give the team memory back");
            await memory.RecordAsync(team, MemoryEntry.Discarded(LearnedValue.Named("currency", "USD")!), "Inès", CancellationToken.None);
            Assert.That((await memory.MemoryAsync(team, CancellationToken.None)).Entries.Count == 3,
                "the SQLite journal did not give the team memory back asynchronously");

            var setup = new TeamSetup(
                new ContractSource(new RepositoryName(Forge.GitHub, "payments/order-api"), new ContractFilePattern("**/openapi.yaml")),
                new DeliveryPlan(DeliveryChannel.Zip, null));
            var setups = new SqliteSetupJournal(database);
            setups.Record(team, new SetupAuthor("nadia"), setup);
            await setups.RecordAsync(team, new SetupAuthor("omar"), setup, CancellationToken.None);

            var openAi = new AiProvider("openai");
            var journal = new SqliteAiUsageJournal(database);
            var call = new AiCalled(openAi, "gpt-4o-mini", "gap-filling", "POST /refunds request.body.amount", new AiScore(1, 1));
            Assert.That(journal.Record(team, call), "the SQLite journal did not keep the first AI call");
            Assert.That(journal.Record(team, call), "the SQLite journal did not keep the second AI call");
            var read = new List<AiCallEntry>();
            Assert.That(journal.Read(team, DateTimeOffset.MinValue, read.Add) && read.Count == 2 && read[0].Call == call && journal.TeamSpaces().SequenceEqual([team]),
                "the SQLite journal did not give the AI calls back");
            Assert.That(await journal.RecordAsync(team, call, CancellationToken.None), "the SQLite journal did not keep an AI call asynchronously");
            var readAsync = new List<AiCallEntry>();
            Assert.That(await journal.ReadAsync(team, DateTimeOffset.MinValue, readAsync.Add, CancellationToken.None) && readAsync.Count == 3
                && (await journal.TeamSpacesAsync(CancellationToken.None)).SequenceEqual([team]),
                "the SQLite journal did not give the AI calls back asynchronously");

            var api = ApiIdentity.Of("acme-payments", "2.3.0");
            var operation = new AnsweredOperation(new OperationPrint(new OperationKey("POST /refunds"), new string('a', 64)),
                new Dictionary<ValuePath, GapAnswer> { [new ValuePath("request.body.amount")] = new("25.00", ValueOrigin.SuggestedBy(openAi, "gpt-4o-mini")) });
            var outputs = new SqliteAiOutputs(database);
            outputs.Update(team, openAi, api, _ => new WrittenAiOutputs([operation]));
            outputs.Update(team, openAi, api, current => current);
            Assert.That(outputs.Written(team, openAi, api).Operations is [var kept] && kept.Print == operation.Print && kept.Answers.Single().Value.Json == "25.00",
                "the SQLite store did not give the AI outputs back");
            await outputs.UpdateAsync(team, openAi, api, current => current, CancellationToken.None);
            Assert.That((await outputs.WrittenAsync(team, openAi, api, CancellationToken.None)).Operations is [var again] && again.Print == operation.Print,
                "the SQLite store did not give the AI outputs back asynchronously");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(folder, recursive: true);
        }
    }
}
