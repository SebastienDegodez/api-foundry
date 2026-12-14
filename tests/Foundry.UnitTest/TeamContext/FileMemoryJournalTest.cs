using System.Text;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The memory journal of each team space on disk (E4.2, PRD H1, §11 Audit, §11 Isolation): one JSON line per confirmation
/// or discard beside the decisions, read back in order; the confirmations read from their tail, the discards never cut and
/// bounded. Real temporary directories, no double.
/// </summary>
public sealed class FileMemoryJournalTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-qa-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly DateTimeOffset Noon = DateTimeOffset.Parse("2026-12-04T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
    private static readonly LearnedValue Customer = LearnedValue.Named("customer.id", "CUS-20931")!;

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-memory-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private string FileOf(string name) => Path.Combine(directory, Payments.Value, name);

    private FileMemoryJournal Journal() => new(directory, new FixedTime(Noon), skipped.Add);

    [Fact]
    public async Task Each_entry_is_one_line_of_its_team_space_journal_read_back_in_order()
    {
        await Journal().RecordAsync(Payments, MemoryEntry.Confirmed(Customer, "p1"), "claire", TestContext.Current.CancellationToken);
        await Journal().RecordAsync(Payments, MemoryEntry.Discarded(Customer), "karim", TestContext.Current.CancellationToken);

        Assert.Equal(
            ["""{"field":"customer.id","value":"CUS-20931","verdict":"CONFIRMED","proposal":"p1","author":"claire","at":"2026-12-04T12:00:00Z"}"""],
            File.ReadAllLines(FileOf("memory.jsonl")));
        Assert.Equal(
            ["""{"field":"customer.id","value":"CUS-20931","verdict":"DISCARDED","proposal":"","author":"karim","at":"2026-12-04T12:00:00Z"}"""],
            File.ReadAllLines(FileOf("memory-discards.jsonl")));
        Assert.Equal([MemoryEntry.Discarded(Customer), MemoryEntry.Confirmed(Customer, "p1")], (await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken)).Entries);
        Assert.Empty((await Journal().MemoryAsync(Claims, TestContext.Current.CancellationToken)).Entries);
    }

    [Fact]
    public async Task Each_entry_recorded_asynchronously_is_read_back_in_order_by_the_async_memory()
    {
        await Journal().RecordAsync(Payments, MemoryEntry.Confirmed(Customer, "p1"), "claire", TestContext.Current.CancellationToken);
        await Journal().RecordAsync(Payments, MemoryEntry.Discarded(Customer), "karim", TestContext.Current.CancellationToken);

        Assert.Equal(
            ["""{"field":"customer.id","value":"CUS-20931","verdict":"CONFIRMED","proposal":"p1","author":"claire","at":"2026-12-04T12:00:00Z"}"""],
            File.ReadAllLines(FileOf("memory.jsonl")));
        Assert.Equal(
            ["""{"field":"customer.id","value":"CUS-20931","verdict":"DISCARDED","proposal":"","author":"karim","at":"2026-12-04T12:00:00Z"}"""],
            File.ReadAllLines(FileOf("memory-discards.jsonl")));
        Assert.Equal([MemoryEntry.Discarded(Customer), MemoryEntry.Confirmed(Customer, "p1")], (await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken)).Entries);
        Assert.Empty((await Journal().MemoryAsync(Claims, TestContext.Current.CancellationToken)).Entries);
    }

    [Fact]
    public async Task Only_the_tail_of_a_long_journal_of_confirmations_is_read_asynchronously()
    {
        const string old = """{"field":"customer.id","value":"CUS-00000","verdict":"CONFIRMED"}""" + "\n";
        Write("memory.jsonl", Repeated(old, FileMemoryJournal.Tail));
        await Journal().RecordAsync(Payments, MemoryEntry.Confirmed(Customer, "p1"), "claire", TestContext.Current.CancellationToken);

        var entries = (await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken)).Entries;

        Assert.Equal(MemoryEntry.Confirmed(Customer, "p1"), entries[^1]);
        var oldRead = entries.Count - 1;
        Assert.InRange(oldRead, (FileMemoryJournal.Tail / old.Length) - 2, (FileMemoryJournal.Tail / old.Length) - 1);
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task A_discard_beyond_the_bound_is_refused_asynchronously_and_an_overlong_file_is_read_in_part()
    {
        await Journal().RecordAsync(Payments, MemoryEntry.Discarded(Customer), "karim", TestContext.Current.CancellationToken);
        File.AppendAllText(FileOf("memory-discards.jsonl"),
            Repeated("""{"field":"order.id","value":"ORD-1","verdict":"DISCARDED","proposal":""}""" + "\n", FileMemoryJournal.MostDiscards));
        var late = LearnedValue.Named("order.id", "ORD-2")!;

        var refused = await Assert.ThrowsAsync<TeamMemoryFullException>(() =>
            Journal().RecordAsync(Payments, MemoryEntry.Discarded(late), "karim", TestContext.Current.CancellationToken).AsTask());

        Assert.Equal(Payments, refused.TeamSpaceId);
        var memory = await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken);
        Assert.True(memory.Discards(Customer));
        Assert.False(memory.Discards(late));
    }

    [Fact]
    public async Task A_single_line_of_discards_beyond_the_bound_is_left_out_by_the_async_memory()
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value));
        using (var file = File.Create(FileOf("memory-discards.jsonl")))
        {
            file.SetLength(4L * FileMemoryJournal.MostDiscards);
        }

        var memory = await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Empty(memory.Entries);
    }

    [Fact]
    public async Task A_line_it_cannot_read_or_out_of_bounds_is_skipped_and_told()
    {
        Write("memory.jsonl", string.Join('\n',
            "not json",
            """{"field":"customer id","value":"x","verdict":"CONFIRMED"}""",
            """{"field":"customer.id","value":"x","verdict":"FORGOTTEN"}""",
            "",
            """{"field":"customer.id","value":"CUS-20931","verdict":"CONFIRMED","extra":1}""") + "\n");

        Assert.Equal([MemoryEntry.Confirmed(Customer, "")], (await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken)).Entries);
        Assert.Equal(3, skipped.Count);
        Assert.All(skipped, told => Assert.Contains(FileOf("memory.jsonl"), told, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Only_the_tail_of_a_long_journal_of_confirmations_is_read()
    {
        const string old = """{"field":"customer.id","value":"CUS-00000","verdict":"CONFIRMED"}""" + "\n";
        Write("memory.jsonl", Repeated(old, FileMemoryJournal.Tail));
        await Journal().RecordAsync(Payments, MemoryEntry.Confirmed(Customer, "p1"), "claire", TestContext.Current.CancellationToken);

        var entries = (await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken)).Entries;

        Assert.Equal(MemoryEntry.Confirmed(Customer, "p1"), entries[^1]);
        var oldRead = entries.Count - 1;
        Assert.InRange(oldRead, (FileMemoryJournal.Tail / old.Length) - 2, (FileMemoryJournal.Tail / old.Length) - 1);
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task A_discard_is_kept_however_long_the_confirmations_grow()
    {
        await Journal().RecordAsync(Payments, MemoryEntry.Discarded(Customer), "karim", TestContext.Current.CancellationToken);
        File.AppendAllText(FileOf("memory.jsonl"),
            Repeated("""{"field":"order.id","value":"ORD-1","verdict":"CONFIRMED","proposal":"p"}""" + "\n", FileMemoryJournal.Tail));

        Assert.True((await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken)).Discards(Customer));
    }

    [Fact]
    public async Task A_discard_beyond_the_bound_is_refused_and_only_the_first_bytes_of_an_overlong_file_are_read()
    {
        await Journal().RecordAsync(Payments, MemoryEntry.Discarded(Customer), "karim", TestContext.Current.CancellationToken);
        File.AppendAllText(FileOf("memory-discards.jsonl"),
            Repeated("""{"field":"order.id","value":"ORD-1","verdict":"DISCARDED","proposal":""}""" + "\n", FileMemoryJournal.MostDiscards));
        var late = LearnedValue.Named("order.id", "ORD-2")!;
        var before = new FileInfo(FileOf("memory-discards.jsonl")).Length;

        var refused = await Assert.ThrowsAsync<TeamMemoryFullException>(async () => await Journal().RecordAsync(Payments, MemoryEntry.Discarded(late), "karim", TestContext.Current.CancellationToken));

        Assert.Equal(Payments, refused.TeamSpaceId);
        Assert.Equal(before, new FileInfo(FileOf("memory-discards.jsonl")).Length);
        File.AppendAllText(FileOf("memory-discards.jsonl"), """{"field":"order.id","value":"ORD-2","verdict":"DISCARDED","proposal":""}""" + "\n");
        var memory = await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken);
        Assert.True(memory.Discards(Customer));
        Assert.False(memory.Discards(late));
    }

    [Fact]
    public async Task A_discard_fills_the_bound_to_its_last_byte_and_the_end_of_line_a_torn_file_needs_counts()
    {
        var line = """{"field":"customer.id","value":"CUS-20931","verdict":"DISCARDED","proposal":"","author":"karim","at":"2026-12-04T12:00:00Z"}""";
        Write("memory-discards.jsonl", new string('x', FileMemoryJournal.MostDiscards - line.Length - 2) + "\n");

        await Journal().RecordAsync(Payments, MemoryEntry.Discarded(Customer), "karim", TestContext.Current.CancellationToken);

        Assert.Equal(FileMemoryJournal.MostDiscards, new FileInfo(FileOf("memory-discards.jsonl")).Length);
        Write("memory-discards.jsonl", new string('x', FileMemoryJournal.MostDiscards - line.Length - 1));
        await Assert.ThrowsAsync<TeamMemoryFullException>(async () => await Journal().RecordAsync(Payments, MemoryEntry.Discarded(Customer), "karim", TestContext.Current.CancellationToken));
        Assert.Equal(FileMemoryJournal.MostDiscards - line.Length - 1, new FileInfo(FileOf("memory-discards.jsonl")).Length);
    }

    [Fact]
    public async Task A_single_line_of_discards_beyond_the_bound_is_left_out_without_being_read_whole()
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value));
        using (var file = File.Create(FileOf("memory-discards.jsonl")))
        {
            file.SetLength(4L * FileMemoryJournal.MostDiscards);
        }

        // The await may resume on another thread: the allocations of the whole process are counted, a read of the whole file
        // being four times the bound.
        var before = GC.GetTotalAllocatedBytes(precise: false);
        var memory = await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken);
        var allocated = GC.GetTotalAllocatedBytes(precise: false) - before;

        Assert.Empty(memory.Entries);
        Assert.InRange(allocated, 0, 3L * FileMemoryJournal.MostDiscards);
    }

    [Fact]
    public async Task The_bound_of_the_discards_counts_every_byte_of_a_line_ended_by_a_carriage_return()
    {
        const string old = """{"field":"order.id","value":"ORD-1","verdict":"DISCARDED","proposal":""}""" + "\r\n";
        const string late = """{"field":"order.id","value":"ORD-2","verdict":"DISCARDED","proposal":""}""" + "\r\n";
        Write("memory-discards.jsonl", string.Concat(Enumerable.Repeat(old, FileMemoryJournal.MostDiscards / old.Length)) + late);

        var memory = await Journal().MemoryAsync(Payments, TestContext.Current.CancellationToken);

        Assert.True(memory.Discards(LearnedValue.Named("order.id", "ORD-1")!));
        Assert.False(memory.Discards(LearnedValue.Named("order.id", "ORD-2")!));
    }

    [Fact]
    public async Task A_journal_linked_outside_the_store_is_refused_and_nothing_is_written_there()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), outside);

            await Assert.ThrowsAsync<IOException>(async () => await Journal().RecordAsync(Payments, MemoryEntry.Confirmed(Customer, "p1"), "claire", TestContext.Current.CancellationToken));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    private void Write(string name, string text)
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value));
        File.WriteAllText(FileOf(name), text, new UTF8Encoding(false));
    }

    /// <summary>The line repeated until the text is beyond this many bytes.</summary>
    private static string Repeated(string line, long bytes) => string.Concat(Enumerable.Repeat(line, (int)(bytes / line.Length) + 1));

    /// <summary>A clock stopped at one instant.</summary>
    private sealed class FixedTime(DateTimeOffset at) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => at;
    }
}
