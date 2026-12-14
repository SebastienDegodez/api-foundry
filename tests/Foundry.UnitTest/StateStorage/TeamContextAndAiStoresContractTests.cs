using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.FirstLaunch;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Ai;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// One suite of the team context and the AI stores, played against each adapter an instance may choose (#617, AC-04): the
/// files of <c>foundry.decisions.directory</c> and the SQLite database whose schema the chart's schema project gives. Each
/// adapter is built as a start of Foundry builds it, from <c>foundry.storage.mode</c> (<c>AddFoundryTeamSpace</c>,
/// <c>AddFoundryAi</c>); every reading comes from a new start, so that it survives a restart.
/// </summary>
public abstract class TeamContextAndAiStoresContractTests : IDisposable
{
    private static readonly DateTimeOffset Noon = DateTimeOffset.Parse("2026-01-06T12:00:00Z", CultureInfo.InvariantCulture);
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly AiProvider OpenAi = new("openai");
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");

    private readonly Clock clock = new(Noon);

    protected string Folder { get; } = Directory.CreateTempSubdirectory("foundry-team-context-").FullName;

    protected string DecisionsDirectory => Path.Combine(Folder, "decisions");

    /// <summary>The settings of a start in this suite's mode.</summary>
    protected abstract Dictionary<string, string?> Settings();

    /// <summary>The lines the setup journal of this team space keeps, as this mode stores them.</summary>
    protected abstract IReadOnlyList<string> SetupLines(TeamSpaceId teamSpace);

    [Fact]
    public void The_memory_keeps_the_discards_then_the_confirmations_of_its_team_space_only()
    {
        var stores = Start();
        var eur = LearnedValue.Named("currency", "EUR")!;
        var gbp = LearnedValue.Named("currency", "GBP")!;
        stores.Memory.Record(Payments, MemoryEntry.Confirmed(eur, "p-1"), "Inès");
        stores.Memory.Record(Claims, MemoryEntry.Confirmed(eur, "c-1"), "Inès");
        stores.Memory.Record(Payments, MemoryEntry.Confirmed(gbp, "p-2"), "Malik");
        Start().Memory.Record(Payments, MemoryEntry.Discarded(gbp), "Inès");

        Assert.Equal([MemoryEntry.Discarded(gbp), MemoryEntry.Confirmed(eur, "p-1"), MemoryEntry.Confirmed(gbp, "p-2")], Start().Memory.Memory(Payments).Entries);
        Assert.Equal([MemoryEntry.Confirmed(eur, "c-1")], Start().Memory.Memory(Claims).Entries);
        Assert.Empty(Start().Memory.Memory(new TeamSpaceId("orders-team")).Entries);
    }

    [Fact]
    public async Task The_async_twins_keep_and_read_the_same_memory_as_the_sync_ones()
    {
        var token = TestContext.Current.CancellationToken;
        var eur = LearnedValue.Named("currency", "EUR")!;
        var gbp = LearnedValue.Named("currency", "GBP")!;
        await Start().Memory.RecordAsync(Payments, MemoryEntry.Confirmed(eur, "p-1"), "Inès", token);
        Start().Memory.Record(Payments, MemoryEntry.Confirmed(gbp, "p-2"), "Malik");
        await Start().Memory.RecordAsync(Payments, MemoryEntry.Discarded(gbp), "Inès", token);
        await Start().Memory.RecordAsync(Claims, MemoryEntry.Confirmed(eur, "c-1"), "Inès", token);

        var memory = await Start().Memory.MemoryAsync(Payments, token);

        Assert.Equal([MemoryEntry.Discarded(gbp), MemoryEntry.Confirmed(eur, "p-1"), MemoryEntry.Confirmed(gbp, "p-2")], memory.Entries);
        Assert.Equal(memory.Entries, Start().Memory.Memory(Payments).Entries);
        Assert.Empty((await Start().Memory.MemoryAsync(new TeamSpaceId("orders-team"), token)).Entries);
    }

    [Fact]
    public async Task A_first_launch_recorded_asynchronously_is_kept_as_the_same_line()
    {
        await Start().Setups.RecordAsync(Payments, new SetupAuthor("nadia"), Setup(null), TestContext.Current.CancellationToken);

        Assert.Equal(
            ["""{"setAt":"2026-01-06T12:00:00Z","author":"nadia","repository":"payments/order-api","contractFiles":"**/openapi.yaml","delivery":"zip","microcks":"skipped"}"""],
            SetupLines(Payments));
    }

    [Fact]
    public void A_first_launch_is_kept_as_the_same_line_who_when_and_what_by_team_space()
    {
        Start().Setups.Record(Payments, new SetupAuthor("nadia"), Setup(null));
        Start().Setups.Record(Payments, new SetupAuthor("omar"), Setup(MicrocksLink.Of("https://microcks.preprod.local", "foundry-reader")));
        Start().Setups.Record(Claims, new SetupAuthor("omar"), Setup(null));

        Assert.Equal(
            [
                """{"setAt":"2026-01-06T12:00:00Z","author":"nadia","repository":"payments/order-api","contractFiles":"**/openapi.yaml","delivery":"zip","microcks":"skipped"}""",
                """{"setAt":"2026-01-06T12:00:00Z","author":"omar","repository":"payments/order-api","contractFiles":"**/openapi.yaml","delivery":"zip","microcks":"https://microcks.preprod.local"}""",
            ],
            SetupLines(Payments));
        Assert.Single(SetupLines(Claims));
    }

    [Fact]
    public void The_AI_calls_are_read_in_the_order_kept_since_the_time_asked_by_team_space()
    {
        var first = Call("POST /refunds", AiCallReason.UnwrittenGaps);
        var again = Call("POST /refunds", AiCallReason.RequestedRegeneration);
        clock.Set(Noon.AddMinutes(-10));
        Assert.True(Start().Usage.Record(Payments, Call("GET /refunds", AiCallReason.UnwrittenGaps)));
        clock.Set(Noon);
        Assert.True(Start().Usage.Record(Payments, first));
        Assert.True(Start().Usage.Record(Claims, Call("POST /claims", AiCallReason.UnwrittenGaps)));
        clock.Set(Noon.AddMinutes(5));
        Assert.True(Start().Usage.Record(Payments, again));

        var read = new List<AiCallEntry>();
        Assert.True(Start().Usage.Read(Payments, Noon, read.Add));

        Assert.Equal([new AiCallEntry(Payments, Noon, first), new AiCallEntry(Payments, Noon.AddMinutes(5), again)], read);
        Assert.Equal([Claims, Payments], Start().Usage.TeamSpaces());
    }

    [Fact]
    public async Task The_async_twins_keep_and_read_the_AI_calls_as_the_sync_ones()
    {
        var token = TestContext.Current.CancellationToken;
        var first = Call("POST /refunds", AiCallReason.UnwrittenGaps);
        var again = Call("POST /refunds", AiCallReason.RequestedRegeneration);
        clock.Set(Noon.AddMinutes(-10));
        Assert.True(await Start().Usage.RecordAsync(Payments, Call("GET /refunds", AiCallReason.UnwrittenGaps), token));
        clock.Set(Noon);
        Assert.True(await Start().Usage.RecordAsync(Payments, first, token));
        Assert.True(await Start().Usage.RecordAsync(Claims, Call("POST /claims", AiCallReason.UnwrittenGaps), token));
        clock.Set(Noon.AddMinutes(5));
        Assert.True(Start().Usage.Record(Payments, again));

        var read = new List<AiCallEntry>();
        Assert.True(await Start().Usage.ReadAsync(Payments, Noon, read.Add, token));

        Assert.Equal([new AiCallEntry(Payments, Noon, first), new AiCallEntry(Payments, Noon.AddMinutes(5), again)], read);
        Assert.Equal([Claims, Payments], await Start().Usage.TeamSpacesAsync(token));
    }

    [Fact]
    public async Task The_async_twins_keep_and_read_the_AI_outputs_and_concurrent_changes_lose_none()
    {
        var token = TestContext.Current.CancellationToken;
        await Start().Outputs.UpdateAsync(Payments, OpenAi, AcmePayments, _ => Outputs(("POST /refunds", "25.00")), token);
        await Start().Outputs.UpdateAsync(Claims, OpenAi, AcmePayments, _ => Outputs(("POST /refunds", "40.00")), token);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(index => Start().Outputs.UpdateAsync(Payments, OpenAi, AcmePayments, current =>
            new WrittenAiOutputs([.. current.Operations, .. Outputs(("GET /refunds/" + index.ToString(CultureInfo.InvariantCulture), "1")).Operations]), token).AsTask()));
        await Start().Outputs.UpdateAsync(Payments, OpenAi, AcmePayments, _ => Outputs(("POST /refunds", "\"" + new string('x', 16 * 1024 * 1024) + "\"")), token);

        Assert.Equal(9, (await Start().Outputs.WrittenAsync(Payments, OpenAi, AcmePayments, token)).Operations.Count);
        Assert.Equal(["POST /refunds request.body.amount 40.00"], Answers(await Start().Outputs.WrittenAsync(Claims, OpenAi, AcmePayments, token)));
        Assert.Empty((await Start().Outputs.WrittenAsync(new TeamSpaceId("orders-team"), OpenAi, AcmePayments, token)).Operations);
    }

    [Fact]
    public void The_AI_outputs_of_each_team_space_provider_and_API_version_are_read_after_a_restart()
    {
        Start().Outputs.Update(Payments, OpenAi, AcmePayments, _ => Outputs(("POST /refunds", "25.00")));
        Start().Outputs.Update(Payments, Copilot, AcmePayments, _ => Outputs(("POST /refunds", "30.00")));
        Start().Outputs.Update(Payments, OpenAi, ApiIdentity.Of("acme-payments", "2.4.0"), _ => Outputs(("POST /refunds", "35.00")));
        Start().Outputs.Update(Claims, OpenAi, AcmePayments, _ => Outputs(("POST /refunds", "40.00")));

        Assert.Equal(["POST /refunds request.body.amount 25.00"], Answers(Start().Outputs.Written(Payments, OpenAi, AcmePayments)));
        Assert.Equal(["POST /refunds request.body.amount 30.00"], Answers(Start().Outputs.Written(Payments, Copilot, AcmePayments)));
        Assert.Equal(["POST /refunds request.body.amount 40.00"], Answers(Start().Outputs.Written(Claims, OpenAi, AcmePayments)));
        Assert.Empty(Start().Outputs.Written(new TeamSpaceId("orders-team"), OpenAi, AcmePayments).Operations);
    }

    [Fact]
    public void A_change_of_the_AI_outputs_starts_from_the_current_ones_and_concurrent_changes_lose_none()
    {
        var outputs = Start().Outputs;
        outputs.Update(Payments, OpenAi, AcmePayments, _ => Outputs(("POST /refunds", "25.00")));

        Parallel.For(0, 8, index => Start().Outputs.Update(Payments, OpenAi, AcmePayments, current =>
            new WrittenAiOutputs([.. current.Operations, .. Outputs(("GET /refunds/" + index.ToString(CultureInfo.InvariantCulture), "1")).Operations])));

        Assert.Equal(9, Start().Outputs.Written(Payments, OpenAi, AcmePayments).Operations.Count);
    }

    [Fact]
    public void AI_outputs_beyond_the_largest_document_are_not_kept_and_the_former_ones_stay()
    {
        Start().Outputs.Update(Payments, OpenAi, AcmePayments, _ => Outputs(("POST /refunds", "25.00")));

        Start().Outputs.Update(Payments, OpenAi, AcmePayments, _ => Outputs(("POST /refunds", "\"" + new string('x', 16 * 1024 * 1024) + "\"")));

        Assert.Equal(["POST /refunds request.body.amount 25.00"], Answers(Start().Outputs.Written(Payments, OpenAi, AcmePayments)));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>The stores of one start of Foundry in this suite's mode.</summary>
    protected Stores Start()
    {
        var settings = Settings();
        settings["foundry:team-spaces:directory"] = Path.Combine(Folder, "team-spaces");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var provider = new ServiceCollection().AddSingleton<TimeProvider>(clock).AddFoundryTeamSpace(configuration).AddFoundryAi(configuration).BuildServiceProvider();
        return new Stores(provider.GetRequiredService<IMemoryJournalGateway>(), provider.GetRequiredService<ISetupJournalGateway>(),
            provider.GetRequiredService<IAiUsageJournalGateway>(), provider.GetRequiredService<IAiOutputsGateway>());
    }

    private static TeamSetup Setup(MicrocksLink? microcks) => new(
        new ContractSource(new RepositoryName(Forge.GitHub, "payments/order-api"), new ContractFilePattern("**/openapi.yaml")),
        new DeliveryPlan(DeliveryChannel.Zip, microcks));

    private static AiCalled Call(string input, AiCallReason reason) => new(OpenAi, "gpt-4o-mini", "gap-filling", input, new AiScore(1, 1), reason);

    private static WrittenAiOutputs Outputs((string Operation, string Answer) answered) =>
        new([new AnsweredOperation(new OperationPrint(new OperationKey(answered.Operation), new string('a', 64)),
            new Dictionary<ValuePath, GapAnswer> { [new ValuePath("request.body.amount")] = new(answered.Answer, ValueOrigin.SuggestedBy(OpenAi, "gpt-4o-mini")) })]);

    private static List<string> Answers(WrittenAiOutputs outputs) =>
        [.. outputs.Operations.SelectMany(operation => operation.Answers.Select(answer => operation.Print.Operation.Value + " " + answer.Key.Text + " " + answer.Value.Json))];

    protected sealed record Stores(IMemoryJournalGateway Memory, ISetupJournalGateway Setups, IAiUsageJournalGateway Usage, IAiOutputsGateway Outputs);

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;

        public void Set(DateTimeOffset time) => current = time;

        public override DateTimeOffset GetUtcNow() => current;
    }
}

/// <summary>The suite on the files of <c>foundry.decisions.directory</c>, the default mode.</summary>
public sealed class FileTeamContextAndAiStoresTests : TeamContextAndAiStoresContractTests
{
    protected override Dictionary<string, string?> Settings() => new() { ["foundry:decisions:directory"] = DecisionsDirectory };

    protected override IReadOnlyList<string> SetupLines(TeamSpaceId teamSpace) => File.ReadAllLines(Path.Combine(DecisionsDirectory, teamSpace.Value, "setups.jsonl"));
}

/// <summary>The suite on a SQLite database whose schema is the one of the chart's schema project: nothing goes to the decisions directory.</summary>
public sealed class SqliteTeamContextAndAiStoresTests : TeamContextAndAiStoresContractTests
{
    private readonly string database;

    public SqliteTeamContextAndAiStoresTests()
    {
        database = SqliteSchema.AppliedIn(Folder);
    }

    [Fact]
    public void Nothing_of_the_team_context_nor_of_the_AI_is_written_in_the_decisions_directory()
    {
        var stores = Start();
        stores.Memory.Record(new TeamSpaceId("payments-team"), MemoryEntry.Discarded(LearnedValue.Named("currency", "GBP")!), "Inès");
        stores.Setups.Record(new TeamSpaceId("payments-team"), new SetupAuthor("nadia"), new TeamSetup(
            new ContractSource(new RepositoryName(Forge.GitHub, "payments/order-api"), new ContractFilePattern("**/openapi.yaml")),
            new DeliveryPlan(DeliveryChannel.Zip, null)));
        Assert.True(stores.Usage.Record(new TeamSpaceId("payments-team"),
            new AiCalled(new AiProvider("openai"), "gpt-4o-mini", "gap-filling", "POST /refunds", new AiScore(1, 1))));
        stores.Outputs.Update(new TeamSpaceId("payments-team"), new AiProvider("openai"), ApiIdentity.Of("acme-payments", "2.3.0"),
            _ => new WrittenAiOutputs([]));

        Assert.False(Directory.Exists(DecisionsDirectory));
    }

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "sqlite",
        ["foundry:storage:sqlite:path"] = database,
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };

    protected override IReadOnlyList<string> SetupLines(TeamSpaceId teamSpace)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = database, Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT line FROM team_setups WHERE team_space = $team ORDER BY position";
        command.Parameters.AddWithValue("$team", teamSpace.Value);
        using var reader = command.ExecuteReader();
        var lines = new List<string>();
        while (reader.Read())
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
    }
}
