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
    public void APullRequestNeitherMergedNorClosedStaysOpened(MergeReadiness said)
    {
        Open("482");

        Follow(new SayingForge(_ => said));

        Assert.Equal([PullRequestState.Opened], journal.Journal(Payments).Entries().Select(entry => entry.State));
    }

    [Fact]
    public void AForgeThatFailsOnOnePullRequestIsLoggedAndTheOthersAreFollowed()
    {
        Open("482");
        Open("488");

        Follow(new SayingForge(number => number == "482"
            ? throw new InvalidOperationException("forge down\nforged line")
            : MergeReadiness.Merged));

        Assert.Equal([PullRequestState.Merged, PullRequestState.Opened],
            journal.Journal(Payments).Entries().OrderByDescending(entry => entry.Opened.Opening.PullRequest.Pin().Number)
                .Select(entry => entry.State));
        Assert.Equal(["payments-team https://git.acme.local/paiements/acme-payments/pull/482 forge down\\u000aforged line"], logged);
    }

    [Fact]
    public void APullRequestSettledOnceIsNotAskedAgain()
    {
        Open("482");
        var forge = new SayingForge(_ => MergeReadiness.Merged);

        Follow(forge);
        Follow(forge);

        Assert.Equal([PullRequestState.Merged], journal.Journal(Payments).Entries().Select(entry => entry.State));
        Assert.Equal(1, forge.Asked);
    }

    private void Follow(SayingForge forge) =>
        new FollowOpenedPullRequestsUseCase(journal, forge, clock, new CollectedLog(logged)).Handle(new FollowOpenedPullRequestsCommand());

    private void Open(string number) => journal.Record(Payments, new ExamplePullRequestOpened(
        new DeliveredExample(
            new ExampleSubject(ApiIdentity.Of("acme-payments", "2.3.0"), new ReviewItemKey(new OperationKey("refunds.create"), new ItemName("example-" + number))),
            new ExampleReview(new ExampleProduction("boundary-values", new ValueOrigins([])), new Reviewer("Claire"))),
        new PullRequestOpening(new PullRequestLocation(
            new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "paiements/acme-payments", "main"), new BranchName("foundry/acme-payments-" + number)),
            new Uri("https://git.acme.local/paiements/acme-payments/pull/" + number), new PullRequestPin(number, DeliveredExamplesForge.Pushed)), Opened)));

    private sealed class SayingForge(Func<string, MergeReadiness> says) : IPullRequestMergesGateway
    {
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

        public ForgeMergeResult Merge(PullRequestLocation pullRequest) => throw new NotSupportedException("the follow-up never merges");
    }

    private sealed class CollectedLog(List<string> lines) : IPullRequestFollowUpLog
    {
        public void NotFollowed(string teamSpaceId, string pullRequest, string failure) => lines.Add(teamSpaceId + " " + pullRequest + " " + failure);
    }
}
