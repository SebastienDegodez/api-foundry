using System.Globalization;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The delivered examples journal kept on disk (FR-104, §11 Audit): an opening and a settlement survive a restart, a pull
/// request settles once whatever the replica, a team space reads only its own file, a line it cannot read is skipped, and no
/// line holds a value of an example (NFR-02). Real temporary directories, no double.
/// </summary>
public sealed class FileDeliveredExamplesJournalTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private const string Address = "https://github.com/paiements/acme-payments/pull/482";

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-delivered-examples-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task KeepsAnOpeningAndItsSettlementAcrossARestartAndReadsOnlyItsOwnTeamSpace()
    {
        var opened = Opened("482", "Claire", [OriginKind.Contract, OriginKind.Traffic]);
        var automatic = Opened("490", Reviewer.TeamRule.Name, []);

        await Journal().RecordAsync(Payments, opened, TestContext.Current.CancellationToken);
        await Journal().RecordAsync(Payments, automatic, TestContext.Current.CancellationToken);
        Assert.True(await Journal().SettleAsync(Payments, Settled(Address, PullRequestState.Merged), TestContext.Current.CancellationToken));

        Assert.Equal([new ExampleDelivery(opened, PullRequestState.Merged), new ExampleDelivery(automatic, PullRequestState.Opened)],
            (await Journal().JournalAsync(Payments, TestContext.Current.CancellationToken)).Entries().OrderBy(entry => entry.Opened.Opening.PullRequest.Pin().Number));
        Assert.Empty((await Journal().JournalAsync(new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken)).Entries());
        Assert.Equal([Payments], await Journal().TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnOpeningAndItsSettlementAreKeptAsynchronouslyAndAPullRequestSettlesOnce()
    {
        var token = TestContext.Current.CancellationToken;
        Assert.Empty(await Journal().TeamSpacesAsync(token));
        var opened = Opened("482", "Claire", [OriginKind.Contract]);
        await Journal().RecordAsync(Payments, opened, token);
        File.AppendAllText(FileOf(Payments), "{torn\n");

        Assert.True(await Journal().SettleAsync(Payments, Settled(Address, PullRequestState.Merged), token));
        Assert.False(await Journal().SettleAsync(Payments, Settled(Address, PullRequestState.Closed), token));

        Assert.Equal([new ExampleDelivery(opened, PullRequestState.Merged)], (await Journal().JournalAsync(Payments, token)).Entries());
        Assert.Empty((await Journal().JournalAsync(new TeamSpaceId("claims-team"), token)).Entries());
        Assert.Equal([Payments], await Journal().TeamSpacesAsync(token));
        Assert.Contains(skipped, told => told.Contains("unreadable", StringComparison.Ordinal));
    }

    [Fact]
    public async Task APullRequestSettlesOnceEvenWhenTwoReplicasSettleItAtOnce()
    {
        await Journal().RecordAsync(Payments, Opened("482", "Claire", []), TestContext.Current.CancellationToken);

        var kept = new bool[8];
        await Parallel.ForAsync(0, kept.Length, async (index, _) => kept[index] = await Journal().SettleAsync(Payments,
            Settled(Address, index % 2 == 0 ? PullRequestState.Merged : PullRequestState.Closed), TestContext.Current.CancellationToken));

        Assert.Single(kept, settled => settled);
        Assert.Equal(2, File.ReadAllLines(FileOf(Payments)).Length);
    }

    [Fact]
    public async Task SkipsALineItCannotReadAndIgnoresUnknownFields()
    {
        await Journal().RecordAsync(Payments, Opened("482", "Claire", []), TestContext.Current.CancellationToken);
        File.AppendAllText(FileOf(Payments), "{torn\n"
            + "{\"line\":\"reopened\",\"address\":\"" + Address + "\"}\n"
            + "{\"line\":\"settled\",\"address\":\"" + Address + "\",\"state\":\"reverted\",\"settledAt\":\"2026-12-11T09:00:00Z\"}\n"
            + "{\"line\":\"settled\",\"address\":\"" + Address + "\",\"state\":\"merged\"}\n"
            + "\n"
            + "{\"line\":\"settled\",\"address\":\"" + Address + "\",\"state\":\"closed\",\"settledAt\":\"2026-12-12T09:00:00Z\",\"later\":1}\n");

        var read = await Journal().JournalAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal([PullRequestState.Closed], read.Entries().Select(entry => entry.State));
        Assert.False(read.ReadWhole);
        Assert.Equal(4, skipped.Count);
        // The operator reads which state no version of the journal writes.
        Assert.Contains(skipped, told => told.Contains("reverted", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnOriginOfALaterVersionReadsAsUnknown()
    {
        await Journal().RecordAsync(Payments, Opened("482", "Claire", [OriginKind.Traffic]), TestContext.Current.CancellationToken);
        File.WriteAllText(FileOf(Payments), File.ReadAllText(FileOf(Payments)).Replace("\"traffic\"", "\"sensor\"", StringComparison.Ordinal));

        Assert.Equal([OriginKind.Unknown], (await Journal().JournalAsync(Payments, TestContext.Current.CancellationToken)).Entries().Single().Opened.Example.Review.Production.Origins.Kinds);
    }

    [Fact]
    public async Task KeepsTheInstantOfTheReviewAndTheStatusOfTheResponseAcrossARestart()
    {
        var reviewedAt = DateTimeOffset.Parse("2026-12-08T09:12:00.250Z", CultureInfo.InvariantCulture);
        var plain = Opened("482", "Claire", []);
        var opened = plain with
        {
            Example = plain.Example with
            {
                Review = new ExampleReview(new ExampleProduction(new ExampleDesign("declared-error", "422"), new ValueOrigins([])),
                    new ExampleAcceptance(new Reviewer("Claire"), reviewedAt)),
            },
        };

        await Journal().RecordAsync(Payments, opened, TestContext.Current.CancellationToken);

        Assert.Equal(opened, (await Journal().JournalAsync(Payments, TestContext.Current.CancellationToken)).Entries().Single().Opened);
        Assert.Contains("\"reviewedAt\":\"2026-12-08T09:12:00.25Z\"", File.ReadAllText(FileOf(Payments)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ALineWrittenBeforeTheInstantOfTheReviewAndTheStatusWereKeptReadsWithNeither()
    {
        await Journal().RecordAsync(Payments, Opened("482", "Claire", []), TestContext.Current.CancellationToken);
        Assert.DoesNotContain("reviewedAt", File.ReadAllText(FileOf(Payments)), StringComparison.Ordinal);

        var review = (await Journal().JournalAsync(Payments, TestContext.Current.CancellationToken)).Entries().Single().Opened.Example.Review;

        Assert.Equal((null, null), (review.Acceptance.At, review.Production.Status));
    }

    [Fact]
    // No value can reach a line: an opening holds none by construction. NFR-02 on the file is proven end to end by
    // DeliveredExamplesApiTest and scenario S2.
    public async Task ALineKeepsTheKindsOfOriginAsCodes()
    {
        await Journal().RecordAsync(Payments, Opened("482", "Claire", [OriginKind.Traffic]), TestContext.Current.CancellationToken);

        var line = File.ReadAllText(FileOf(Payments));
        Assert.Contains("\"origins\":[\"traffic\"]", line, StringComparison.Ordinal);
        Assert.Contains("\"line\":\"opened\"", line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AFolderThatNamesNoTeamSpaceIsSkippedAndTold()
    {
        await Journal().RecordAsync(Payments, Opened("482", "Claire", []), TestContext.Current.CancellationToken);
        Directory.CreateDirectory(Path.Combine(directory, "Not A Team"));
        File.WriteAllText(Path.Combine(directory, "Not A Team", "delivered-examples.jsonl"), "");
        Directory.CreateDirectory(Path.Combine(directory, "claims-team"));

        Assert.Equal([Payments], await Journal().TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Single(skipped);
    }

    [Fact]
    public async Task NoTeamSpaceWithoutTheFolder()
    {
        Assert.Empty(await new FileDeliveredExamplesJournal(Path.Combine(directory, "missing")).TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ABlankDirectoryIsRefused(string blank)
    {
        Assert.ThrowsAny<ArgumentException>(() => new FileDeliveredExamplesJournal(blank));
    }

    [Theory]
    [InlineData("Record", "teamSpaceId")]
    [InlineData("Record", "opened")]
    [InlineData("Settle", "teamSpaceId")]
    [InlineData("Settle", "settled")]
    [InlineData("Journal", "teamSpaceId")]
    public async Task EveryArgumentIsRequired(string member, string parameter)
    {
        Func<Task> call = (member, parameter) switch
        {
            ("Record", "teamSpaceId") => async () => await Journal().RecordAsync(null!, Opened("482", "Claire", []), TestContext.Current.CancellationToken),
            ("Record", _) => async () => await Journal().RecordAsync(Payments, null!, TestContext.Current.CancellationToken),
            ("Settle", "teamSpaceId") => async () => await Journal().SettleAsync(null!, Settled(Address, PullRequestState.Merged), TestContext.Current.CancellationToken),
            ("Settle", _) => async () => await Journal().SettleAsync(Payments, null!, TestContext.Current.CancellationToken),
            _ => async () => await Journal().JournalAsync(null!, TestContext.Current.CancellationToken),
        };

        await Assert.ThrowsAsync<ArgumentNullException>(parameter, call);
    }

    private string FileOf(TeamSpaceId teamSpace) => Path.Combine(directory, teamSpace.Value, "delivered-examples.jsonl");

    private FileDeliveredExamplesJournal Journal() => new(directory, message => { lock (skipped) { skipped.Add(message); } });

    private static ExamplePullRequestOpened Opened(string number, string reviewer, OriginKind[] origins) => new(
        new DeliveredExample(
            new ExampleSubject(ApiIdentity.Of("acme-payments", "2.3.0"),
                new ReviewItemKey(new OperationKey("POST /refunds"), new ItemName("remboursement-" + number))),
            new ExampleReview(new ExampleProduction("boundary-values", new ValueOrigins([.. origins])), new Reviewer(reviewer))),
        new PullRequestOpening(
            new PullRequestLocation(
                new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "paiements/acme-payments", "main"),
                    new BranchName("foundry/acme-payments-2.3.0-" + number)),
                new Uri("https://github.com/paiements/acme-payments/pull/" + number), new PullRequestPin(number, new MergeCommit("8d2f3b6c"))),
            DateTimeOffset.Parse("2026-12-10T09:00:00.123Z", CultureInfo.InvariantCulture)));

    private static PullRequestSettled Settled(string address, PullRequestState state) =>
        new(new PullRequestAddress(address), new PullRequestSettlement(state, DateTimeOffset.Parse("2026-12-11T09:00:00Z", CultureInfo.InvariantCulture)));
}
