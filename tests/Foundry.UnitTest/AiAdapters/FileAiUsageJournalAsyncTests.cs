using System.Text;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// The asynchronous members of the AI usage journal on disk: the same calls kept and read back as the synchronous ones, a
/// failure answered false, never an error, and a cancelled caller cancelled. Real temporary directories, no double.
/// </summary>
public sealed class FileAiUsageJournalAsyncTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-04T09:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
    private static readonly AiCalled Call = new(new AiProvider("openai"), "gpt-4o-mini", "gap-filling", "POST /pastry request.body.price (price)", new AiScore(16, 25));

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-ai-usage-async-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string FileOf(TeamSpaceId teamSpaceId, string name = "ai-calls.jsonl") => Path.Combine(directory, teamSpaceId.Value, name);

    private FileAiUsageJournal Journal(DateTimeOffset? at = null) => new(directory, new FixedTime(at ?? Now), skipped.Add);

    private static async Task<List<AiCallEntry>> CallsAsync(FileAiUsageJournal journal, TeamSpaceId teamSpaceId, DateTimeOffset? since = null)
    {
        var read = new List<AiCallEntry>();
        Assert.True(await journal.ReadAsync(teamSpaceId, since ?? DateTimeOffset.MinValue, read.Add, Token));
        return read;
    }

    [Fact]
    public async Task KeepsEachCallOfATeamSpaceInItsOwnFileStampedWhenKept()
    {
        var journal = Journal();

        Assert.True(await journal.RecordAsync(Payments, Call, Token));

        Assert.Equal([new AiCallEntry(Payments, Now, Call)], await CallsAsync(journal, Payments));
        Assert.Empty(await CallsAsync(journal, Claims));
        Assert.Equal([Payments], await journal.TeamSpacesAsync(Token));
    }

    [Fact]
    public async Task ReadsWhatTheSynchronousMemberKeptAndTheOtherWayRound()
    {
        var journal = Journal();
        await journal.RecordAsync(Payments, Call with { Model = "sync" }, TestContext.Current.CancellationToken);
        await journal.RecordAsync(Payments, Call with { Model = "async" }, Token);

        Assert.Equal(["sync", "async"], (await CallsAsync(journal, Payments)).Select(entry => entry.Call.Model));
        var read = new List<AiCallEntry>();
        Assert.True(journal.Read(Payments, DateTimeOffset.MinValue, read.Add));
        Assert.Equal(["sync", "async"], read.Select(entry => entry.Call.Model));
    }

    [Fact]
    public async Task GivesOnlyTheCallsKeptSinceTheTimeAsked()
    {
        await Journal(Now.AddSeconds(-10)).RecordAsync(Payments, Call with { Model = "old" }, Token);
        await Journal(Now).RecordAsync(Payments, Call with { Model = "new" }, Token);

        Assert.Equal(["new"], (await CallsAsync(Journal(), Payments, Now.AddSeconds(-1))).Select(entry => entry.Call.Model));
    }

    [Fact]
    public async Task SkipsAnUnreadableLineAndALineBeyondItsBound()
    {
        await Journal().RecordAsync(Payments, Call, Token);
        File.AppendAllText(FileOf(Payments), "{torn\n", Encoding.UTF8);
        File.AppendAllText(FileOf(Payments), "{\"at\":\"2026-12-04T09:00:00Z\",\"input\":\"" + new string('x', FileAiUsageJournal.LongestLine) + "\"}\n", Encoding.UTF8);
        await Journal().RecordAsync(Payments, Call, Token);

        Assert.Equal(2, (await CallsAsync(Journal(), Payments)).Count);
        Assert.Contains(skipped, message => message.Contains("unreadable line", StringComparison.Ordinal));
        Assert.Contains(skipped, message => message.Contains("beyond", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReportsAFinalLineBeyondItsBoundWithoutEndOfLine()
    {
        await Journal().RecordAsync(Payments, Call, Token);
        File.AppendAllText(FileOf(Payments), "{\"at\":\"2026-12-04T09:00:00Z\",\"input\":\"" + new string('x', FileAiUsageJournal.LongestLine), Encoding.UTF8);

        Assert.Single(await CallsAsync(Journal(), Payments));
        Assert.Contains(skipped, message => message.Contains("beyond", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AFullFileBecomesThePreviousOneAndBothAreRead()
    {
        var journal = Journal();
        await journal.RecordAsync(Payments, Call, Token);
        File.AppendAllText(FileOf(Payments), new string(' ', (int)FileAiUsageJournal.LargestFile) + "\n", Encoding.UTF8);

        await journal.RecordAsync(Payments, Call, Token);

        Assert.True(new FileInfo(FileOf(Payments)).Length < 1024, "the full file was not set aside: " + new FileInfo(FileOf(Payments)).Length);
        Assert.True(new FileInfo(FileOf(Payments, "ai-calls.previous.jsonl")).Length > FileAiUsageJournal.LargestFile);
        Assert.Equal(2, (await CallsAsync(journal, Payments)).Count);
        Assert.Empty(Directory.EnumerateFiles(Path.GetDirectoryName(FileOf(Payments))!, "*.tmp"));
    }

    [Fact]
    public async Task StartsALineAfterAFileThatDoesNotEndOne()
    {
        await Journal().RecordAsync(Payments, Call, Token);
        File.AppendAllText(FileOf(Payments), "{torn", Encoding.UTF8);

        await Journal().RecordAsync(Payments, Call, Token);

        Assert.Equal(2, (await CallsAsync(Journal(), Payments)).Count);
    }

    [Fact]
    public async Task ACallThatCannotBeAppendedOrAJournalThatCannotBeReadIsAnsweredFalseNeverAnError()
    {
        var notADirectory = Path.Combine(directory, "file");
        File.WriteAllText(notADirectory, "");
        Directory.CreateDirectory(FileOf(Claims));

        Assert.False(await new FileAiUsageJournal(notADirectory).RecordAsync(Payments, Call, Token));
        Assert.False(await Journal().ReadAsync(Claims, DateTimeOffset.MinValue, _ => { }, Token));
        Assert.True(await Journal().RecordAsync(Payments, Call, Token));
    }

    [Fact]
    public async Task AJournalLinkedElsewhereIsNeitherWrittenNorRead()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        var elsewhere = Directory.CreateTempSubdirectory("foundry-ai-usage-async-elsewhere-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(elsewhere, "ai-calls.jsonl"), "{\"at\":\"2026-12-04T09:00:00Z\",\"provider\":\"openai\"}\n");
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), elsewhere);

            Assert.False(await Journal().RecordAsync(Payments, Call, Token));
            Assert.False(await Journal().ReadAsync(Payments, DateTimeOffset.MinValue, _ => { }, Token));
        }
        finally
        {
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    [Fact]
    public async Task ListsOnlyTheFoldersOfTeamSpacesHoldingAJournal()
    {
        Directory.CreateDirectory(Path.Combine(directory, "Not A Space"));
        await Journal().RecordAsync(Claims, Call, Token);

        Assert.Equal([Claims], await Journal().TeamSpacesAsync(Token));
        Assert.Empty(await new FileAiUsageJournal(Path.Combine(directory, "absent")).TeamSpacesAsync(Token));
    }

    [Fact]
    public async Task SpacesAreWrittenAndReadAtOnceFromManyTasks()
    {
        var journal = Journal();
        var done = new List<Task<bool>>();
        for (var call = 0; call < 100; call++)
        {
            var space = call % 2 == 0 ? Payments : Claims;
            done.Add(journal.RecordAsync(space, Call, Token).AsTask());
            done.Add(journal.ReadAsync(space, DateTimeOffset.MinValue, _ => { }, Token).AsTask());
        }

        Assert.All(await Task.WhenAll(done), Assert.True);
        Assert.Equal(50, (await CallsAsync(journal, Payments)).Count);
    }

    [Fact]
    public async Task ACancelledCallerIsCancelled()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Journal().RecordAsync(Payments, Call, cancelled.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Journal().ReadAsync(Payments, DateTimeOffset.MinValue, _ => { }, cancelled.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Journal().TeamSpacesAsync(cancelled.Token));
    }

    /// <summary>A clock stopped at one instant.</summary>
    private sealed class FixedTime(DateTimeOffset at) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => at;
    }
}
