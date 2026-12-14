using System.Globalization;
using System.Text;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// The path decisions journal keeps every decision, in order, per team space, and a new journal on the same directory
/// reads them back: a correction survives a restart and applies to the calls that follow (E2.12). Real temporary
/// directories, no double.
/// </summary>
public sealed class FilePathDecisionJournalTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Orders = new("orders-team");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-path-decisions-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task The_decisions_kept_asynchronously_are_read_back_in_their_order()
    {
        var token = TestContext.Current.CancellationToken;

        await Journal().RecordAsync(Payments, Confirmed("/carts/{cartId}", "2026-12-03T15:01:00Z"), token);
        await Journal().RecordAsync(Payments, Confirmed("/orders/{orderId}", "2026-12-03T15:02:00Z"), token);

        var read = await Journal().DecisionsAsync(Payments, token);
        Assert.Equal(2, read.Count);
        Assert.Empty(await Journal().DecisionsAsync(Orders, token));
    }

    private string FileOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, "path-decisions.jsonl");

    [Fact]
    public async Task ReadsBackEveryDecisionInOrderAfterARestart()
    {
        var confirmed = Confirmed("/carts/{cartId}", "2026-12-03T15:01:00Z");
        var corrected = new PathPatternDecided(new PathCorrection(Pattern("/orders/{orderId}"), Pattern("/orders/history")),
            new PathDecisionStamp(new Decider("karim"), At("2026-12-03T15:02:00.5Z")));
        var journal = Journal();
        await journal.RecordAsync(Payments, confirmed, TestContext.Current.CancellationToken);
        await journal.RecordAsync(Payments, corrected, TestContext.Current.CancellationToken);

        var read = await Journal().DecisionsAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal([Text(confirmed), Text(corrected)], read.Select(Text));
        Assert.Equal([confirmed.Stamp, corrected.Stamp], read.Select(decided => decided.Stamp));
    }

    [Fact]
    public async Task ATeamSpaceReadsOnlyItsOwnJournal()
    {
        var journal = Journal();
        await journal.RecordAsync(Orders, Confirmed("/carts/{cartId}", "2026-12-03T15:01:00Z"), TestContext.Current.CancellationToken);

        Assert.Empty(await journal.DecisionsAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Single(await journal.DecisionsAsync(Orders, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SkipsALineItCannotReadAndIgnoresAFieldItDoesNotKnow()
    {
        Append("{\"decision\":\"CONFIRMED\",\"pattern\":\"/carts/{cartId}\",\"decider\":\"karim\","
            + "\"decidedAt\":\"2026-12-03T15:01:00Z\",\"note\":\"later field\"}");
        Append("{\"decision\":\"MERGED\",\"pattern\":\"/carts/{cartId}\",\"decider\":\"karim\","
            + "\"decidedAt\":\"2026-12-03T15:02:00Z\"}");
        Append("{\"decision\":\"CORRECTED\",\"pattern\":\"/carts/{cartId}\",\"corrected\":\"/baskets/{id}\","
            + "\"decider\":\"karim\",\"decidedAt\":\"2026-12-03T15:03:00Z\"}");
        Append("{\"decision\":\"CORRECTED\",\"pattern\":\"/carts/{cartId}\",\"decider\":\"karim\",\"decidedAt\":\"2026-12-03T15:03:00Z\"}");
        Append("{\"decision\":\"CONFIRMED\",\"pattern\":");

        var read = await Journal().DecisionsAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal([Text(Confirmed("/carts/{cartId}", "2026-12-03T15:01:00Z"))], read.Select(Text));
        Assert.Equal(4, skipped.Count);
    }

    [Fact]
    public async Task ClosesALineTornByACrashBeforeTheNextDecision()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FileOf(Payments))!);
        File.WriteAllText(FileOf(Payments), "{\"decision\":\"CONFIRMED\",\"pattern\":");
        var confirmed = Confirmed("/carts/{cartId}", "2026-12-03T15:04:00Z");
        var journal = Journal();
        await journal.RecordAsync(Payments, confirmed, TestContext.Current.CancellationToken);
        await journal.RecordAsync(Payments, confirmed, TestContext.Current.CancellationToken);

        Assert.Equal(2, (await journal.DecisionsAsync(Payments, TestContext.Current.CancellationToken)).Count);
        Assert.Equal(3, File.ReadAllLines(FileOf(Payments)).Length);
    }

    [Fact]
    public async Task ReadsTheEarlierLinesWhenTheLastIsCutInTheMiddleOfACharacter()
    {
        var confirmed = Confirmed("/carts/{cartId}", "2026-12-03T15:05:00Z");
        var journal = Journal();
        await journal.RecordAsync(Payments, confirmed, TestContext.Current.CancellationToken);
        var torn = Encoding.UTF8.GetBytes("{\"decision\":\"CONFIRMED\",\"pattern\":\"/café");
        using (var stream = new FileStream(FileOf(Payments), FileMode.Append))
        {
            stream.Write(torn, 0, torn.Length - 1);
        }

        Assert.Single(await journal.DecisionsAsync(Payments, TestContext.Current.CancellationToken));
        await journal.RecordAsync(Payments, confirmed, TestContext.Current.CancellationToken);
        Assert.Equal(2, (await journal.DecisionsAsync(Payments, TestContext.Current.CancellationToken)).Count);
    }

    [Fact]
    public async Task AJournalThatCannotBeReadIsRefused()
    {
        Directory.CreateDirectory(FileOf(Payments));

        await Assert.ThrowsAnyAsync<Exception>(async () => await Journal().DecisionsAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AJournalLinkedOutsideTheStoreIsRefused()
    {
        var outside = Path.Combine(Directory.CreateTempSubdirectory("foundry-outside-").FullName, "path-decisions.jsonl");
        try
        {
            File.WriteAllText(outside, "");
            Directory.CreateDirectory(Path.GetDirectoryName(FileOf(Payments))!);
            File.CreateSymbolicLink(FileOf(Payments), outside);

            await Assert.ThrowsAsync<IOException>(async () => await Journal().RecordAsync(Payments, Confirmed("/carts/{cartId}", "2026-12-03T15:01:00Z"), TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<IOException>(async () => await Journal().DecisionsAsync(Payments, TestContext.Current.CancellationToken));
            Assert.Equal("", File.ReadAllText(outside));
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(outside)!, recursive: true);
        }
    }

    private void Append(string line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FileOf(Payments))!);
        File.AppendAllText(FileOf(Payments), line + "\n");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ABlankDirectoryIsRefused(string blank)
    {
        Assert.ThrowsAny<ArgumentException>(() => new FilePathDecisionJournal(blank));
    }

    [Theory]
    [InlineData("Record", "teamSpaceId")]
    [InlineData("Record", "decided")]
    [InlineData("Decisions", "teamSpaceId")]
    public async Task EveryArgumentIsRequired(string member, string parameter)
    {
        Func<Task> call = (member, parameter) switch
        {
            ("Record", "teamSpaceId") => async () => await Journal().RecordAsync(null!, Confirmed("/carts/{cartId}", "2026-12-03T15:01:00Z"), TestContext.Current.CancellationToken),
            ("Record", _) => async () => await Journal().RecordAsync(Payments, null!, TestContext.Current.CancellationToken),
            _ => async () => await Journal().DecisionsAsync(null!, TestContext.Current.CancellationToken),
        };

        await Assert.ThrowsAsync<ArgumentNullException>(parameter, call);
    }

    private FilePathDecisionJournal Journal() => new(directory, message => { lock (skipped) { skipped.Add(message); } });

    private static PathPatternDecided Confirmed(string text, string at) =>
        new(new PathConfirmation(Pattern(text)), new PathDecisionStamp(new Decider("karim"), At(at)));

    private static PathPattern Pattern(string text) => PathPattern.Parse(text, NamingOrigin.Person());

    private static DateTimeOffset At(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);

    /// <summary>A decision as text: path patterns compare by their text.</summary>
    private static string Text(PathPatternDecided decided) => decided.Decision switch
    {
        PathConfirmation confirmation => "confirmed " + confirmation.Pattern.Text(),
        PathCorrection correction => "corrected " + correction.Proposed.Text() + " " + correction.Corrected.Text(),
        _ => "unknown",
    };
}
