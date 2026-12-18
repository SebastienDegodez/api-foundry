using System.Text;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// The AI usage journal on disk (PRD §11 Audit, §11 Isolation): each team space's calls in its own file, stamped, bounded,
/// read back one at a time in the order they were kept and only since the time asked; a failure answered false, never an
/// error; team spaces written and read from many threads at once. Real temporary directories, no double.
/// </summary>
public sealed class FileAiUsageJournalTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-04T09:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
    private static readonly AiCalled Call = new(new AiProvider("openai"), "gpt-4o-mini", "gap-filling", "POST /pastry request.body.price (price)", new AiScore(16, 25));

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-ai-usage-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private string FileOf(TeamSpaceId teamSpaceId, string name = "ai-calls.jsonl") => Path.Combine(directory, teamSpaceId.Value, name);

    private FileAiUsageJournal Journal(DateTimeOffset? at = null) => new(directory, new FixedTime(at ?? Now), skipped.Add);

    private static async Task<List<AiCallEntry>> Calls(FileAiUsageJournal journal, TeamSpaceId teamSpaceId, DateTimeOffset? since = null)
    {
        var read = new List<AiCallEntry>();
        Assert.True(await journal.ReadAsync(teamSpaceId, since ?? DateTimeOffset.MinValue, read.Add, TestContext.Current.CancellationToken));
        return read;
    }

    [Fact]
    public async Task KeepsEachCallOfATeamSpaceInItsOwnFileStampedWhenKept()
    {
        var journal = Journal();

        Assert.True(await journal.RecordAsync(Payments, Call, TestContext.Current.CancellationToken));

        Assert.Equal([new AiCallEntry(Payments, Now, Call)], await Calls(journal, Payments));
        Assert.Equal("0.64", (await Calls(journal, Payments))[0].Call.Score.Text());
        Assert.Empty(await Calls(journal, Claims));
        Assert.Equal([Payments], await journal.TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.True(File.Exists(FileOf(Payments)));
    }

    [Fact]
    public async Task KeepsTheCallsInTheOrderTheyWereKeptWithTheirTimes()
    {
        await Journal(Now.AddSeconds(-10)).RecordAsync(Payments, Call with { Model = "first" }, TestContext.Current.CancellationToken);
        await Journal(Now).RecordAsync(Payments, Call with { Model = "second" }, TestContext.Current.CancellationToken);
        await Journal(Now.AddSeconds(5)).RecordAsync(Payments, Call with { Model = "third" }, TestContext.Current.CancellationToken);

        var read = await Calls(Journal(), Payments);

        Assert.Equal(["first", "second", "third"], read.Select(entry => entry.Call.Model));
        Assert.Equal([Now.AddSeconds(-10), Now, Now.AddSeconds(5)], read.Select(entry => entry.At));
    }

    [Fact]
    public async Task ATeamSpaceReadsOnlyItsOwnJournal()
    {
        var journal = Journal();
        await journal.RecordAsync(Claims, Call with { Model = "claims" }, TestContext.Current.CancellationToken);

        Assert.Empty(await Calls(journal, Payments));
        Assert.Equal(["claims"], (await Calls(journal, Claims)).Select(entry => entry.Call.Model));
    }

    [Fact]
    public async Task ReadsTheCallsAgainAfterARestartAndSkipsAnUnreadableLine()
    {
        await Journal().RecordAsync(Payments, Call, TestContext.Current.CancellationToken);
        File.AppendAllText(FileOf(Payments), "{torn", Encoding.UTF8);
        await Journal().RecordAsync(Payments, Call, TestContext.Current.CancellationToken);

        Assert.Equal(2, (await Calls(Journal(), Payments)).Count);
        Assert.Contains(skipped, message => message.Contains("unreadable line", StringComparison.Ordinal));
    }

    [Fact]
    public async Task KeepsWhyACallWasMadeAndReadsALineWithoutReasonAsACallAboutUnwrittenGaps()
    {
        await Journal().RecordAsync(Payments, Call with { Reason = AiCallReason.RequestedRegeneration }, TestContext.Current.CancellationToken);
        File.AppendAllText(
            FileOf(Payments),
            "{\"at\":\"2026-12-04T09:00:00Z\",\"provider\":\"openai\",\"model\":\"gpt-4o-mini\",\"skill\":\"gap-filling\",\"input\":\"x\",\"accepted\":1,\"asked\":1}\n",
            Encoding.UTF8);

        Assert.Equal([AiCallReason.RequestedRegeneration, AiCallReason.UnwrittenGaps], (await Calls(Journal(), Payments)).Select(entry => entry.Call.Reason));
    }

    [Fact]
    public async Task ReadsALineWrittenWithAFractionOfSecondAndFieldsAddedLater() =>
        Assert.Equal(
            "gap-filling",
            (await ReadAfter("{\"at\":\"2026-12-04T09:00:00.1234567Z\",\"later\":true,\"provider\":\"openai\",\"model\":\"m\",\"skill\":\"gap-filling\",\"input\":\"i\",\"accepted\":2,\"asked\":3,\"reason\":\"requested-regeneration\"}\n"))
                .Call.Skill);

    [Fact]
    public async Task CutsTheInputModelAndSkillToTheirBound()
    {
        var journal = Journal();

        await journal.RecordAsync(Payments, new AiCalled(new AiProvider("openai"), new string('m', 100), new string('s', 600), new string('i', 3000), new AiScore(0, 1)), TestContext.Current.CancellationToken);

        var kept = (await Calls(journal, Payments))[0].Call;
        Assert.Equal(FileAiUsageJournal.LongestName, kept.Model.Length);
        Assert.Equal(FileAiUsageJournal.LongestSkill, kept.Skill.Length);
        Assert.Equal(FileAiUsageJournal.LongestInput, kept.Input.Length);
    }

    [Fact]
    public async Task NeverTearsACharacterAtTheBoundNorWritesALoneSurrogate()
    {
        var journal = Journal();
        var emoji = "\U0001F370";

        Assert.True(await journal.RecordAsync(Payments, Call with { Model = new string('m', 63) + emoji, Input = "\uD83C lone" }, TestContext.Current.CancellationToken));

        var kept = (await Calls(journal, Payments))[0].Call;
        Assert.Equal(new string('m', 63), kept.Model);
        Assert.Equal("\uFFFD lone", kept.Input);
    }

    [Fact]
    public async Task AFullFileBecomesThePreviousOneAndBothAreRead()
    {
        var journal = Journal();
        foreach (var _ in Enumerable.Range(0, 1001))
        {
            await journal.RecordAsync(Payments, Call, TestContext.Current.CancellationToken);
        }

        Assert.Equal(1001, (await Calls(journal, Payments)).Count);

        File.AppendAllText(FileOf(Payments), new string(' ', (int)FileAiUsageJournal.LargestFile) + "\n", Encoding.UTF8);
        await journal.RecordAsync(Payments, Call, TestContext.Current.CancellationToken);

        Assert.True(new FileInfo(FileOf(Payments)).Length < 1024, "the full file was not set aside: " + new FileInfo(FileOf(Payments)).Length);
        Assert.True(new FileInfo(FileOf(Payments, "ai-calls.previous.jsonl")).Length > FileAiUsageJournal.LargestFile);
        Assert.Equal(1002, (await Calls(journal, Payments)).Count);
        Assert.Empty(Directory.EnumerateFiles(Path.GetDirectoryName(FileOf(Payments))!, "*.tmp"));
    }

    [Fact]
    public async Task GivesOnlyTheCallsKeptSinceTheTimeAskedWithoutParsingTheOthers()
    {
        await Journal(Now.AddSeconds(-60)).RecordAsync(Payments, Call, TestContext.Current.CancellationToken);
        await Journal().RecordAsync(Payments, Call, TestContext.Current.CancellationToken);

        Assert.Equal([new AiCallEntry(Payments, Now, Call)], await Calls(Journal(), Payments, Now));
        Assert.True(FileAiUsageJournal.KeptBefore("{\"at\":\"2026-12-04T08:59:00Z\",\"provider\":\"openai\"}", Now));
        Assert.False(FileAiUsageJournal.KeptBefore("{\"at\":\"2026-12-04T09:00:00Z\",\"provider\":\"openai\"}", Now));
        Assert.False(FileAiUsageJournal.KeptBefore("{\"at\":\"yesterday\"}", Now));
        Assert.False(FileAiUsageJournal.KeptBefore("{\"at\":\"2026-12-04T08:59:00Z", Now));
        Assert.False(FileAiUsageJournal.KeptBefore("{\"provider\":\"openai\",\"at\":\"2026-12-04T08:59:00Z\"}", Now));
    }

    [Fact]
    public async Task DoesNotOpenAPreviousFileLastWrittenBeforeTheTimeAsked()
    {
        await Journal().RecordAsync(Payments, Call, TestContext.Current.CancellationToken);
        var previous = FileOf(Payments, "ai-calls.previous.jsonl");
        File.Copy(FileOf(Payments), previous);
        File.SetLastWriteTimeUtc(previous, Now.UtcDateTime.AddSeconds(-1));

        Assert.Single(await Calls(Journal(), Payments, Now));

        File.SetLastWriteTimeUtc(previous, Now.UtcDateTime);

        Assert.Equal(2, (await Calls(Journal(), Payments, Now)).Count);
    }

    [Fact]
    public async Task ALineBeyondItsBoundIsNoCallAndTheNextOnesAreRead()
    {
        await Journal().RecordAsync(Payments, Call, TestContext.Current.CancellationToken);
        File.AppendAllText(FileOf(Payments), "{\"at\":\"2026-12-04T09:00:00Z\",\"input\":\"" + new string('x', FileAiUsageJournal.LongestLine) + "\"}\n", Encoding.UTF8);
        await Journal().RecordAsync(Payments, Call, TestContext.Current.CancellationToken);

        Assert.Equal(2, (await Calls(Journal(), Payments)).Count);
        Assert.Contains(skipped, message => message.Contains("beyond", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AFinalLineBeyondItsBoundWithoutEndOfLineIsReportedToo()
    {
        await Journal().RecordAsync(Payments, Call, TestContext.Current.CancellationToken);
        File.AppendAllText(FileOf(Payments), "{\"at\":\"2026-12-04T09:00:00Z\",\"input\":\"" + new string('x', FileAiUsageJournal.LongestLine), Encoding.UTF8);

        Assert.Single(await Calls(Journal(), Payments));
        Assert.Contains(skipped, message => message.Contains("beyond", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ACallThatCannotBeAppendedIsAnsweredFalseNeverAnError()
    {
        var notADirectory = Path.Combine(directory, "file");
        File.WriteAllText(notADirectory, "");

        Assert.False(await new FileAiUsageJournal(notADirectory).RecordAsync(Payments, Call, TestContext.Current.CancellationToken));
        Assert.True(await Journal().RecordAsync(Payments, Call, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AJournalThatCannotBeReadIsAnsweredFalseNeverAnError()
    {
        Directory.CreateDirectory(FileOf(Payments));

        Assert.False(await Journal().ReadAsync(Payments, DateTimeOffset.MinValue, _ => { }, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AJournalLinkedElsewhereIsNeitherWrittenNorRead()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        var elsewhere = Directory.CreateTempSubdirectory("foundry-ai-usage-elsewhere-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(elsewhere, "ai-calls.jsonl"), "{\"at\":\"2026-12-04T09:00:00Z\",\"provider\":\"openai\"}\n");
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), elsewhere);

            Assert.False(await Journal().RecordAsync(Payments, Call, TestContext.Current.CancellationToken));
            Assert.False(await Journal().ReadAsync(Payments, DateTimeOffset.MinValue, _ => { }, TestContext.Current.CancellationToken));
            Assert.Equal("{\"at\":\"2026-12-04T09:00:00Z\",\"provider\":\"openai\"}\n", File.ReadAllText(Path.Combine(elsewhere, "ai-calls.jsonl")));
        }
        finally
        {
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    [Fact]
    public async Task SpacesAreWrittenAndReadAtOnceFromManyThreads()
    {
        var journal = Journal();
        var done = new List<Task<bool>>();
        for (var call = 0; call < 200; call++)
        {
            var space = call % 2 == 0 ? Payments : Claims;
            done.Add(Task.Run(async () => await journal.RecordAsync(space, Call, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken));
            done.Add(Task.Run(async () => await journal.ReadAsync(space, DateTimeOffset.MinValue, _ => { }, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken));
        }

        Assert.All(await Task.WhenAll(done), Assert.True);
        Assert.Equal(100, (await Calls(journal, Payments)).Count);
        Assert.Equal(100, (await Calls(journal, Claims)).Count);
    }

    [Fact]
    public async Task ListsOnlyTheFoldersOfTeamSpacesHoldingAJournal()
    {
        Directory.CreateDirectory(Path.Combine(directory, "Not A Space"));
        Directory.CreateDirectory(Path.Combine(directory, "orders-team"));
        File.WriteAllText(Path.Combine(directory, "orders-team", "decisions.jsonl"), "{}\n");
        await Journal().RecordAsync(Claims, Call, TestContext.Current.CancellationToken);

        Assert.Equal([Claims], await Journal().TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await new FileAiUsageJournal(Path.Combine(directory, "absent")).TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    private async Task<AiCallEntry> ReadAfter(string line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FileOf(Payments))!);
        File.WriteAllText(FileOf(Payments), line);
        return Assert.Single(await Calls(Journal(), Payments));
    }

    /// <summary>A clock stopped at one instant.</summary>
    private sealed class FixedTime(DateTimeOffset at) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => at;
    }
}
