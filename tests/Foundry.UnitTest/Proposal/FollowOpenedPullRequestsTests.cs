using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveredExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What delivered-examples.feature does not reach (FR-104): a forge that says a pull request is neither merged nor closed
/// settles nothing, and a forge that fails on one pull request is logged on one line while the others are followed.
/// </summary>
public sealed class FollowOpenedPullRequestsTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly DateTimeOffset Opened = DateTimeOffset.Parse("2026-12-10T09:00:00Z", CultureInfo.InvariantCulture);

    private readonly InMemoryDeliveredExamplesJournal journal = new();
    private readonly FixedDecisionClock clock = new();
    private readonly List<string> logged = [];

    [Theory]
    [InlineData(MergeReadiness.Ready)]
    [InlineData(MergeReadiness.Waiting)]
    [InlineData(MergeReadiness.Blocked)]
    [InlineData(MergeReadiness.Retargeted)]
    public async Task APullRequestNeitherMergedNorClosedStaysOpened(MergeReadiness said)
    {
        Open("482");

        await Follow(new SayingForge(_ => said));

        Assert.Equal([PullRequestState.Opened], journal.Journal(Payments).Entries().Select(entry => entry.State));
    }

    [Fact]
    public async Task AForgeThatFailsOnOnePullRequestIsLoggedAndTheOthersAreFollowed()
    {
        Open("482");
        Open("488");

        await Follow(new SayingForge(number => number == "482"
            ? throw new InvalidOperationException("forge down\nforged line")
            : MergeReadiness.Merged));

        Assert.Equal([PullRequestState.Merged, PullRequestState.Opened],
            journal.Journal(Payments).Entries().OrderByDescending(entry => entry.Opened.Opening.PullRequest.Pin().Number)
                .Select(entry => entry.State));
        Assert.Equal(["payments-team https://git.acme.local/paiements/acme-payments/pull/482 forge down\\u000aforged line"], logged);
    }

    [Fact]
    public async Task APullRequestSettledOnceIsNotAskedAgain()
    {
        Open("482");
        var forge = new SayingForge(_ => MergeReadiness.Merged);

        await Follow(forge);
        await Follow(forge);

        Assert.Equal([PullRequestState.Merged], journal.Journal(Payments).Entries().Select(entry => entry.State));
        Assert.Equal(1, forge.Asked);
    }

    [Fact]
    public async Task AStopWhileThePullRequestIsBeingSettledDoesNotCutTheSettlement()
    {
        Open("482");
        using CancellationTokenSource stop = new();
        var forge = new SayingForge(_ => MergeReadiness.Merged);

        await new FollowOpenedPullRequestsUseCase(new StoppingSettlements(journal, stop), forge, clock, new CollectedLog(logged)).HandleAsync(new FollowOpenedPullRequestsCommand(PassId.New()), stop.Token);

        Assert.Equal([PullRequestState.Merged], journal.Journal(Payments).Entries().Select(entry => entry.State));
        Assert.Empty(logged);
    }

    [Fact]
    public async Task AStopBeforeTheFirstSettlementSettlesNothing()
    {
        Open("482");
        using CancellationTokenSource stop = new();
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new FollowOpenedPullRequestsUseCase(journal, new SayingForge(_ => MergeReadiness.Merged), clock, new CollectedLog(logged))
            .HandleAsync(new FollowOpenedPullRequestsCommand(PassId.New()), stop.Token));

        Assert.Equal([PullRequestState.Opened], journal.Journal(Payments).Entries().Select(entry => entry.State));
    }

    private async Task Follow(SayingForge forge) =>
        await new FollowOpenedPullRequestsUseCase(journal, forge, clock, new CollectedLog(logged)).HandleAsync(new FollowOpenedPullRequestsCommand(PassId.New()), TestContext.Current.CancellationToken);

    private void Open(string number) => journal.Record(Payments, new ExamplePullRequestOpened(
        new DeliveredExample(
            new ExampleSubject(ApiIdentity.Of("acme-payments", "2.3.0"), new ReviewItemKey(new OperationKey("refunds.create"), new ItemName("example-" + number))),
            new ExampleReview(new ExampleProduction("boundary-values", new ValueOrigins([])), new Reviewer("Claire"))),
        new PullRequestOpening(new PullRequestLocation(
            new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "paiements/acme-payments", "main"), new BranchName("foundry/acme-payments-" + number)),
            new Uri("https://git.acme.local/paiements/acme-payments/pull/" + number), new PullRequestPin(number, DeliveredExamplesForge.Pushed)), Opened)));

    private sealed class SayingForge(Func<string, MergeReadiness> says) : IPullRequestMergesGateway
    {
        public ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException("It is never asked to close.");

        public int Asked { get; private set; }

        public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromResult(StatusOf(pullRequest));

        public ForgePullRequestStatus StatusOf(PullRequestLocation pullRequest)
        {
            Asked++;
            return new(pullRequest.Pin().Number, DeliveredExamplesForge.Pushed.Value, says(pullRequest.Pin().Number), "");
        }

        public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromException<ForgeMergeResult>(new NotSupportedException("the follow-up never merges"));
    }

    private sealed class StoppingSettlements(IDeliveredExamplesJournalGateway inner, CancellationTokenSource stop) : IDeliveredExamplesJournalGateway
    {
        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) =>
            inner.RecordAsync(teamSpaceId, opened, cancellationToken);

        public ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken)
        {
            stop.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            return inner.SettleAsync(teamSpaceId, settled, cancellationToken);
        }

        public ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            inner.JournalAsync(teamSpaceId, cancellationToken);

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) =>
            inner.TeamSpacesAsync(cancellationToken);
    }

    private sealed class CollectedLog(List<string> lines) : IPullRequestFollowUpLog
    {
        public void NotFollowed(string teamSpaceId, string pullRequest, string failure) => lines.Add(teamSpaceId + " " + pullRequest + " " + failure);
    }
}
