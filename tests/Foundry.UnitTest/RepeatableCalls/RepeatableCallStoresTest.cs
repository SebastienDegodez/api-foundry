using System.Globalization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.RepeatableCalls;

/// <summary>
/// The calls asked with an idempotency key, in files and in SQLite, on two replicas: one alone takes a key, its answer reads back on the
/// other as it was given, and nothing is left of one past its time.
/// </summary>
public sealed class RepeatableCallStoresTest : IDisposable
{
    private static readonly RepeatableCallId Id = new(new string('a', 64));
    private static readonly CallPrint Print = new("print");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-repeatable-call-stores-").FullName;
    private readonly PassTime clock = new();
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_calls_that_start_at_once_one_alone_takes_the_key(string mode)
    {
        IRepeatableCallRepository first = StoreOf(mode), second = StoreOf(mode);

        foreach (var round in Enumerable.Range(0, 50))
        {
            RepeatableCallId id = new(round.ToString("x64", CultureInfo.InvariantCulture));
            using Barrier together = new(4);
            var starts = await Task.WhenAll(Enumerable.Range(0, 4).Select(rank => Task.Factory.StartNew(
                async () =>
                {
                    together.SignalAndWait(Stop);
                    return await Record.ExceptionAsync(() => (rank % 2 == 0 ? first : second).AddAsync(RepeatableCall.Started(id, Print), InAnHour, Stop));
                },
                Stop, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap()));

            Assert.Single(starts, start => start is null);
            Assert.Equal(3, starts.OfType<FirstCallRunningException>().Count());
        }
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task An_answer_reads_back_as_given_on_every_replica(string mode)
    {
        IRepeatableCallRepository first = StoreOf(mode), second = StoreOf(mode);
        await StartAsync(first);

        Assert.Equal(new CallRecord(Print, CallAnswer.Awaited), (await second.FindAsync(Id, Stop))!.Record);
        await first.SaveAsync(new RepeatableCall(Id, new CallRecord(Print, CallAnswer.Of("{\"é\":\"\\u0000\"}"))), InAnHour, Stop);

        var kept = await second.FindAsync(Id, Stop);
        Assert.Equal((Id, new CallRecord(Print, CallAnswer.Of("{\"é\":\"\\u0000\"}"))), (kept!.Id, kept.Record));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_call_removed_or_never_made_reads_as_none_and_its_key_serves_again(string mode)
    {
        var store = StoreOf(mode);
        await store.RemoveAsync(Id, Stop);
        Assert.Null(await store.FindAsync(Id, Stop));
        await StartAsync(store);

        await store.RemoveAsync(Id, Stop);

        Assert.Null(await store.FindAsync(Id, Stop));
        await StartAsync(store);
        Assert.NotNull(await store.FindAsync(Id, Stop));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Nothing_is_left_of_a_call_past_its_time_once_another_starts(string mode)
    {
        var store = StoreOf(mode);
        await StartAsync(store);
        clock.Now = InAnHour;
        Assert.Null(await store.FindAsync(Id, Stop));

        RepeatableCallId other = new(new string('b', 64));
        await store.AddAsync(RepeatableCall.Started(other, Print), InAnHour, Stop);

        Assert.NotNull(await store.FindAsync(other, Stop));
        clock.Now = clock.Now.AddHours(-1);
        Assert.Null(await store.FindAsync(Id, Stop));
    }

    [Fact]
    public async Task A_file_cut_short_holds_no_key()
    {
        var store = StoreOf("file");
        await StartAsync(store);
        var file = Path.Combine(folder, ".repeatable-calls", Id.Value);
        await File.WriteAllBytesAsync(file, [1, 2], Stop);

        Assert.Null(await store.FindAsync(Id, Stop));
        await StartAsync(store);
        Assert.NotNull(await store.FindAsync(Id, Stop));
    }

    [Fact]
    public async Task What_a_writer_left_unfinished_when_it_stopped_is_deleted_at_the_next_start()
    {
        var store = StoreOf("file");
        await StartAsync(store);
        var left = Path.Combine(folder, ".repeatable-calls", Id.Value + ".0f.tmp");
        await File.WriteAllTextAsync(left, "an answer", Stop);

        await store.AddAsync(RepeatableCall.Started(new RepeatableCallId(new string('b', 64)), Print), InAnHour, Stop);

        Assert.False(File.Exists(left));
        Assert.NotNull(await store.FindAsync(Id, Stop));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private DateTimeOffset InAnHour => clock.Now.AddHours(1);

    private Task StartAsync(IRepeatableCallRepository store) => store.AddAsync(RepeatableCall.Started(Id, Print), InAnHour, Stop);

    private IRepeatableCallRepository StoreOf(string mode)
    {
        if (mode == "file")
        {
            return new FileRepeatableCalls(folder, clock);
        }

        database ??= SqliteSchema.AppliedIn(folder);
        return new DatabaseRepeatableCalls(new SqliteStateDatabase(database), clock);
    }
}
