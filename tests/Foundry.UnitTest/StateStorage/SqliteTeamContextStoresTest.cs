using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.FirstLaunch;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// What the SQLite adapters of the team context and the AI do beyond the suite both modes play (#617): the bounds of the
/// file mode kept on rows (the tail of the confirmations, the room of the discards, two slices of AI calls, the largest
/// AI outputs); a row no version of Foundry wrote reads as absent and is told; a database that cannot be read or written
/// is answered as the files answer; every argument is required.
/// </summary>
public sealed class SqliteTeamContextStoresTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly DateTimeOffset Noon = DateTimeOffset.Parse("2027-01-06T12:00:00Z", CultureInfo.InvariantCulture);
    private static readonly AiProvider OpenAi = new("openai");
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly LearnedValue Gbp = LearnedValue.Named("currency", "GBP")!;
    private static readonly LearnedValue Eur = LearnedValue.Named("currency", "EUR")!;

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sqlite-team-context-").FullName;
    private readonly List<string> skipped = [];
    private readonly string path;
    private readonly SqliteStateDatabase database;

    public SqliteTeamContextStoresTest()
    {
        path = SqliteSchema.AppliedIn(folder);
        database = new SqliteStateDatabase(path);
    }

    [Fact]
    public void Only_the_confirmations_of_the_last_bytes_are_read_and_the_discards_whatever_they_follow()
    {
        var memory = new SqliteMemoryJournal(database, new Fixed(Noon), skipped.Add);
        memory.Record(Payments, MemoryEntry.Confirmed(Eur, "p-1"), "Inès");
        memory.Record(Payments, MemoryEntry.Discarded(Gbp), "Inès");
        Filler(discarded: 0, FileMemoryJournal.Tail - 200);
        memory.Record(Payments, MemoryEntry.Confirmed(Gbp, "p-2"), "Inès");

        Assert.Equal([MemoryEntry.Discarded(Gbp), MemoryEntry.Confirmed(Gbp, "p-2")], memory.Memory(Payments).Entries);
        Assert.Single(skipped);
    }

    [Fact]
    public async Task An_async_discard_fills_the_room_of_the_discards_to_its_last_byte_and_one_beyond_is_refused()
    {
        var token = TestContext.Current.CancellationToken;
        var memory = new SqliteMemoryJournal(database, new Fixed(Noon), skipped.Add);
        await memory.RecordAsync(Payments, MemoryEntry.Discarded(Gbp), "Inès", token);
        var line = Count("SELECT sum(length(CAST(line AS BLOB)) + 1) FROM team_memory");
        Filler(discarded: 1, FileMemoryJournal.MostDiscards - 2 * line);

        await memory.RecordAsync(Payments, MemoryEntry.Discarded(Eur), "Inès", token);
        var refused = await Assert.ThrowsAsync<TeamMemoryFullException>(async () => await memory.RecordAsync(Payments, MemoryEntry.Discarded(LearnedValue.Named("currency", "USD")!), "Inès", token));

        Assert.Equal(Payments, refused.TeamSpaceId);
        Assert.Equal((long)FileMemoryJournal.MostDiscards, Count("SELECT sum(length(CAST(line AS BLOB)) + 1) FROM team_memory"));
        Assert.Equal([MemoryEntry.Discarded(Gbp), MemoryEntry.Discarded(Eur)], (await memory.MemoryAsync(Payments, token)).Entries);
    }

    [Fact]
    public async Task Only_the_confirmations_of_the_last_bytes_are_read_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var memory = new SqliteMemoryJournal(database, new Fixed(Noon), skipped.Add);
        await memory.RecordAsync(Payments, MemoryEntry.Confirmed(Eur, "p-1"), "Inès", token);
        Filler(discarded: 0, FileMemoryJournal.Tail - 200);
        await memory.RecordAsync(Payments, MemoryEntry.Confirmed(Gbp, "p-2"), "Inès", token);

        Assert.Equal([MemoryEntry.Confirmed(Gbp, "p-2")], (await memory.MemoryAsync(Payments, token)).Entries);
    }

    [Fact]
    public void A_discard_fills_the_room_of_the_discards_to_its_last_byte_and_one_beyond_is_refused()
    {
        var memory = new SqliteMemoryJournal(database, new Fixed(Noon), skipped.Add);
        memory.Record(Payments, MemoryEntry.Discarded(Gbp), "Inès");
        var line = Count("SELECT sum(length(CAST(line AS BLOB)) + 1) FROM team_memory");
        Filler(discarded: 1, FileMemoryJournal.MostDiscards - 2 * line);

        memory.Record(Payments, MemoryEntry.Discarded(Eur), "Inès");
        var refused = Assert.Throws<TeamMemoryFullException>(() => memory.Record(Payments, MemoryEntry.Discarded(LearnedValue.Named("currency", "USD")!), "Inès"));

        Assert.Equal(Payments, refused.TeamSpaceId);
        Assert.Equal((long)FileMemoryJournal.MostDiscards, Count("SELECT sum(length(CAST(line AS BLOB)) + 1) FROM team_memory"));
        Assert.Equal([MemoryEntry.Discarded(Gbp), MemoryEntry.Discarded(Eur)], memory.Memory(Payments).Entries);
    }

    [Fact]
    public void A_full_slice_of_AI_calls_starts_the_next_one_and_the_slice_before_it_is_deleted()
    {
        var journal = new SqliteAiUsageJournal(database, new Fixed(Noon), skipped.Add);
        Assert.True(journal.Record(Payments, Call("first")));
        Calls(slice: 0, FileAiUsageJournal.LargestFile);
        Assert.True(journal.Record(Payments, Call("second")));
        Calls(slice: 1, FileAiUsageJournal.LargestFile);
        Assert.True(journal.Record(Payments, Call("third")));

        var read = new List<string>();
        Assert.True(journal.Read(Payments, Noon, entry => read.Add(entry.Call.Input)));

        Assert.Equal(["second", "third"], read);
        Assert.Equal([1L, 2L], Slices());
    }

    [Fact]
    public async Task An_async_call_into_a_full_slice_starts_the_next_one_and_the_slice_before_it_is_deleted()
    {
        var token = TestContext.Current.CancellationToken;
        var journal = new SqliteAiUsageJournal(database, new Fixed(Noon), skipped.Add);
        Assert.True(await journal.RecordAsync(Payments, Call("first"), token));
        Calls(slice: 0, FileAiUsageJournal.LargestFile);
        Assert.True(await journal.RecordAsync(Payments, Call("second"), token));
        Calls(slice: 1, FileAiUsageJournal.LargestFile);
        Assert.True(await journal.RecordAsync(Payments, Call("third"), token));

        var read = new List<string>();
        Assert.True(await journal.ReadAsync(Payments, Noon, entry => read.Add(entry.Call.Input), token));

        Assert.Equal(["second", "third"], read);
        Assert.Equal([1L, 2L], Slices());
    }

    [Fact]
    public async Task An_async_call_into_a_slice_up_to_its_bound_stays_in_it()
    {
        var token = TestContext.Current.CancellationToken;
        var journal = new SqliteAiUsageJournal(database, new Fixed(Noon), skipped.Add);
        Assert.True(await journal.RecordAsync(Payments, Call("first"), token));
        Calls(slice: 0, FileAiUsageJournal.LargestFile - Count("SELECT sum(length(CAST(line AS BLOB)) + 1) FROM ai_calls"));

        Assert.True(await journal.RecordAsync(Payments, Call("second"), token));

        Assert.Equal([0L], Slices());
    }

    [Fact]
    public void A_slice_up_to_its_bound_takes_one_more_call()
    {
        var journal = new SqliteAiUsageJournal(database, new Fixed(Noon), skipped.Add);
        Assert.True(journal.Record(Payments, Call("first")));
        Calls(slice: 0, FileAiUsageJournal.LargestFile - Count("SELECT sum(length(CAST(line AS BLOB)) + 1) FROM ai_calls"));

        Assert.True(journal.Record(Payments, Call("second")));

        Assert.Equal([0L], Slices());
    }

    [Fact]
    public void Calls_kept_before_the_time_asked_are_not_given()
    {
        var clock = new Fixed(Noon);
        var journal = new SqliteAiUsageJournal(database, clock, skipped.Add);
        Assert.True(journal.Record(Payments, Call("before")));
        clock.At = Noon.AddSeconds(1);
        Assert.True(journal.Record(Payments, Call("at")));
        clock.At = Noon.AddSeconds(2);
        Assert.True(journal.Record(Payments, Call("after")));

        var read = new List<string>();
        Assert.True(journal.Read(Payments, Noon.AddSeconds(1), entry => read.Add(entry.Call.Input)));

        Assert.Equal(["at", "after"], read);
    }

    [Fact]
    public void Unreadable_rows_read_as_absent_and_are_told()
    {
        SqliteSchema.Execute(path,
            "INSERT INTO team_memory (team_space, discarded, line) VALUES ('payments-team', 0, 'not json'),"
            + "('payments-team', 1, '{\"field\":\"currency\",\"value\":\"GBP\",\"verdict\":\"FORGOTTEN\"}'),"
            + "('payments-team', 1, '{\"field\":\"" + new string('a', 200) + "\",\"value\":\"GBP\",\"verdict\":\"DISCARDED\"}');"
            + "INSERT INTO ai_calls (team_space, slice, kept_at, line) VALUES ('payments-team', 0, 0, '{ not json');"
            + "INSERT INTO ai_outputs (team_space, provider, api, version, document) VALUES ('payments-team', 'openai', 'acme-payments', '2.3.0', 'not json'),"
            + "('payments-team', 'copilot-cli', 'acme-payments', '2.3.0', '{\"provider\":\"openai\",\"api\":\"acme-payments\",\"version\":\"2.3.0\",\"operations\":[]}'),"
            + "('payments-team', 'other', 'acme-payments', '2.3.0', 'null');");

        Assert.Empty(new SqliteMemoryJournal(database, skipped: skipped.Add).Memory(Payments).Entries);
        var read = new List<AiCallEntry>();
        Assert.True(new SqliteAiUsageJournal(database, skipped: skipped.Add).Read(Payments, DateTimeOffset.MinValue, read.Add));
        Assert.Empty(read);
        Assert.Empty(new SqliteAiOutputs(database, skipped.Add).Written(Payments, OpenAi, AcmePayments).Operations);
        Assert.Empty(new SqliteAiOutputs(database, skipped.Add).Written(Payments, new AiProvider("copilot-cli"), AcmePayments).Operations);
        Assert.Empty(new SqliteAiOutputs(database, skipped.Add).Written(Payments, new AiProvider("other"), AcmePayments).Operations);
        Assert.Equal(7, skipped.Count);
    }

    [Fact]
    public void Unreadable_AI_outputs_are_replaced_by_the_next_ones()
    {
        SqliteSchema.Execute(path,
            "INSERT INTO ai_outputs (team_space, provider, api, version, document) VALUES ('payments-team', 'openai', 'acme-payments', '2.3.0', 'not json')");
        var outputs = new SqliteAiOutputs(database, skipped.Add);

        outputs.Update(Payments, OpenAi, AcmePayments, current => current.Operations.Count == 0 ? new WrittenAiOutputs([Answered()]) : current);

        Assert.Equal([Answered().Print], outputs.Written(Payments, OpenAi, AcmePayments).Operations.Select(operation => operation.Print));
    }

    [Fact]
    public void A_database_that_cannot_be_read_or_written_is_answered_as_the_files_answer()
    {
        SqliteSchema.Execute(path, "DROP TABLE ai_calls; DROP TABLE ai_outputs");
        var journal = new SqliteAiUsageJournal(database, new Fixed(Noon), skipped.Add);
        var outputs = new SqliteAiOutputs(database, skipped.Add);

        Assert.False(journal.Record(Payments, Call("lost")));
        Assert.False(journal.Read(Payments, Noon, _ => { }));
        Assert.Empty(outputs.Written(Payments, OpenAi, AcmePayments).Operations);
        Assert.Throws<SqliteException>(() => outputs.Update(Payments, OpenAi, AcmePayments, current => current));
        Assert.Equal(3, skipped.Count);
    }

    [Fact]
    public async Task A_database_that_cannot_be_read_or_written_is_answered_asynchronously_as_the_files_answer()
    {
        var token = TestContext.Current.CancellationToken;
        SqliteSchema.Execute(path, "DROP TABLE ai_calls; DROP TABLE ai_outputs");
        var journal = new SqliteAiUsageJournal(database, new Fixed(Noon), skipped.Add);
        var outputs = new SqliteAiOutputs(database, skipped.Add);

        Assert.False(await journal.RecordAsync(Payments, Call("lost"), token));
        Assert.False(await journal.ReadAsync(Payments, Noon, _ => { }, token));
        Assert.Empty((await outputs.WrittenAsync(Payments, OpenAi, AcmePayments, token)).Operations);
        await Assert.ThrowsAsync<SqliteException>(async () => await outputs.UpdateAsync(Payments, OpenAi, AcmePayments, current => current, token));
        Assert.Equal(3, skipped.Count);
    }

    [Fact]
    public async Task Unreadable_rows_read_asynchronously_as_absent_and_are_told()
    {
        var token = TestContext.Current.CancellationToken;
        SqliteSchema.Execute(path,
            "INSERT INTO team_memory (team_space, discarded, line) VALUES ('payments-team', 0, 'not json');"
            + "INSERT INTO ai_calls (team_space, slice, kept_at, line) VALUES ('payments-team', 0, 0, '{ not json'), ('-not-a-team', 0, 0, '{}');"
            + "INSERT INTO ai_outputs (team_space, provider, api, version, document) VALUES ('payments-team', 'openai', 'acme-payments', '2.3.0', 'not json');");

        Assert.Empty((await new SqliteMemoryJournal(database, skipped: skipped.Add).MemoryAsync(Payments, token)).Entries);
        var read = new List<AiCallEntry>();
        var journal = new SqliteAiUsageJournal(database, skipped: skipped.Add);
        Assert.True(await journal.ReadAsync(Payments, DateTimeOffset.MinValue, read.Add, token));
        Assert.Empty(read);
        Assert.Equal([Payments], await journal.TeamSpacesAsync(token));
        Assert.Empty((await new SqliteAiOutputs(database, skipped.Add).WrittenAsync(Payments, OpenAi, AcmePayments, token)).Operations);
        Assert.Equal(3, skipped.Count);
    }

    [Fact]
    public async Task Every_argument_of_the_async_twins_is_required()
    {
        var token = TestContext.Current.CancellationToken;
        var memory = new SqliteMemoryJournal(database);
        var setups = new SqliteSetupJournal(database);
        var journal = new SqliteAiUsageJournal(database);
        var outputs = new SqliteAiOutputs(database);

        await Assert.ThrowsAsync<ArgumentNullException>(async () => await memory.RecordAsync(null!, MemoryEntry.Discarded(Gbp), "Inès", token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await memory.RecordAsync(Payments, null!, "Inès", token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await memory.MemoryAsync(null!, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await setups.RecordAsync(null!, new SetupAuthor("nadia"), Setup(), token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await setups.RecordAsync(Payments, null!, Setup(), token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await setups.RecordAsync(Payments, new SetupAuthor("nadia"), null!, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await journal.RecordAsync(null!, Call("x"), token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await journal.RecordAsync(Payments, null!, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await journal.ReadAsync(null!, Noon, _ => { }, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await journal.ReadAsync(Payments, Noon, null!, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await outputs.WrittenAsync(null!, OpenAi, AcmePayments, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await outputs.WrittenAsync(Payments, null!, AcmePayments, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await outputs.WrittenAsync(Payments, OpenAi, null!, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await outputs.UpdateAsync(null!, OpenAi, AcmePayments, current => current, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await outputs.UpdateAsync(Payments, null!, AcmePayments, current => current, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await outputs.UpdateAsync(Payments, OpenAi, null!, current => current, token));
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await outputs.UpdateAsync(Payments, OpenAi, AcmePayments, null!, token));
    }

    [Fact]
    public void Every_argument_is_required()
    {
        var memory = new SqliteMemoryJournal(database);
        var setups = new SqliteSetupJournal(database);
        var journal = new SqliteAiUsageJournal(database);
        var outputs = new SqliteAiOutputs(database);

        Assert.Throws<ArgumentNullException>(() => new SqliteMemoryJournal(null!));
        Assert.Throws<ArgumentNullException>(() => new SqliteSetupJournal(null!));
        Assert.Throws<ArgumentNullException>(() => new SqliteAiUsageJournal(null!));
        Assert.Throws<ArgumentNullException>(() => new SqliteAiOutputs(null!));
        Assert.Throws<ArgumentNullException>(() => memory.Record(null!, MemoryEntry.Discarded(Gbp), "Inès"));
        Assert.Throws<ArgumentNullException>(() => memory.Record(Payments, null!, "Inès"));
        Assert.Throws<ArgumentNullException>(() => memory.Memory(null!));
        Assert.Throws<ArgumentNullException>(() => setups.Record(null!, new SetupAuthor("nadia"), Setup()));
        Assert.Throws<ArgumentNullException>(() => setups.Record(Payments, null!, Setup()));
        Assert.Throws<ArgumentNullException>(() => setups.Record(Payments, new SetupAuthor("nadia"), null!));
        Assert.Throws<ArgumentNullException>(() => journal.Record(null!, Call("x")));
        Assert.Throws<ArgumentNullException>(() => journal.Record(Payments, null!));
        Assert.Throws<ArgumentNullException>(() => journal.Read(null!, Noon, _ => { }));
        Assert.Throws<ArgumentNullException>(() => journal.Read(Payments, Noon, null!));
        Assert.Throws<ArgumentNullException>(() => outputs.Written(null!, OpenAi, AcmePayments));
        Assert.Throws<ArgumentNullException>(() => outputs.Written(Payments, null!, AcmePayments));
        Assert.Throws<ArgumentNullException>(() => outputs.Written(Payments, OpenAi, null!));
        Assert.Throws<ArgumentNullException>(() => outputs.Update(null!, OpenAi, AcmePayments, current => current));
        Assert.Throws<ArgumentNullException>(() => outputs.Update(Payments, null!, AcmePayments, current => current));
        Assert.Throws<ArgumentNullException>(() => outputs.Update(Payments, OpenAi, null!, current => current));
        Assert.Throws<ArgumentNullException>(() => outputs.Update(Payments, OpenAi, AcmePayments, null!));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static TeamSetup Setup() => new(
        new ContractSource(new RepositoryName(Forge.GitHub, "payments/order-api"), new ContractFilePattern("**/openapi.yaml")),
        new DeliveryPlan(DeliveryChannel.Zip, null));

    private static AiCalled Call(string input) => new(OpenAi, "gpt-4o-mini", "gap-filling", input, new AiScore(1, 1));

    private static AnsweredOperation Answered() => new(new OperationPrint(new OperationKey("POST /refunds"), new string('a', 64)),
        new Dictionary<ValuePath, GapAnswer> { [new ValuePath("request.body.amount")] = new("25.00", ValueOrigin.SuggestedBy(OpenAi, "gpt-4o-mini")) });

    /// <summary>One unreadable row of payments-team's memory that counts for that many bytes, its end of line included.</summary>
    private void Filler(int discarded, long bytes) =>
        SqliteSchema.Execute(path, "INSERT INTO team_memory (team_space, discarded, line) VALUES ('payments-team', " + discarded.ToString(CultureInfo.InvariantCulture)
            + ", '" + new string('x', checked((int)bytes - 1)) + "')");

    /// <summary>One row of payments-team's AI calls in that slice, kept before noon, that counts for that many bytes.</summary>
    private void Calls(long slice, long bytes) =>
        SqliteSchema.Execute(path, "INSERT INTO ai_calls (team_space, slice, kept_at, line) VALUES ('payments-team', " + slice.ToString(CultureInfo.InvariantCulture)
            + ", 0, '" + new string('x', checked((int)bytes - 1)) + "')");

    private List<long> Slices()
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT slice FROM ai_calls ORDER BY slice";
        using var reader = command.ExecuteReader();
        var slices = new List<long>();
        while (reader.Read())
        {
            slices.Add(reader.GetInt64(0));
        }

        return slices;
    }

    private long Count(string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (long)command.ExecuteScalar()!;
    }

    private sealed class Fixed(DateTimeOffset at) : TimeProvider
    {
        public DateTimeOffset At { get; set; } = at;

        public override DateTimeOffset GetUtcNow() => At;
    }
}
