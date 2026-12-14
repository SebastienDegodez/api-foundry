namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

public sealed class AutomaticMergeTests
{
    private static readonly ProposalId Proposal = new("7f3a9c2e");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly DateTimeOffset Since = DateTimeOffset.Parse("2026-12-04T11:02:00Z", System.Globalization.CultureInfo.InvariantCulture);

    private static readonly PullRequestLocation PullRequest = new(
        new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"),
            new BranchName("foundry/order-api-1.3-7f3a9c2e")),
        new Uri("https://github.com/payments/order-api/pull/42"),
        new PullRequestPin("42", new MergeCommit("8d2f3b6")));

    [Fact]
    public void AwaitsTheForgeForItsProposalOnly()
    {
        AutomaticMerge merge = AutomaticMerge.Awaiting(Proposal, Payments, PullRequest, Since);
        Assert.True(merge.IsAwaiting());
        Assert.True(merge.IsFor(Proposal, Payments));
        Assert.False(merge.IsFor(Proposal, new TeamSpaceId("claims-team")));
        Assert.False(merge.IsFor(new ProposalId("other"), Payments));
        Assert.Equal(Proposal, merge.ProposalId());
        Assert.Equal(Payments, merge.TeamSpaceId());
        Assert.Equal(PullRequest, merge.PullRequest());
        Assert.Equal(new MergeStatus(MergeState.Awaiting, new MergeOutcome(null, "")), merge.Status());
    }

    [Fact]
    public void JournalsTheMergeWithItsPullRequestAndCommitThenIsMergedForGood()
    {
        AutomaticMerge merge = AutomaticMerge.Awaiting(Proposal, Payments, PullRequest, Since);
        List<Verdict> journaled = [];
        merge.Merge(new MergeCommit("9f8e7d6c"), journaled.Add);
        Assert.Equal(
            [Verdict.AutomaticallyMerged(new DecisionReason("https://github.com/payments/order-api/pull/42 · 9f8e7d6c"))],
            journaled);
        Assert.Equal(new MergeStatus(MergeState.Merged, new MergeOutcome(null, "9f8e7d6c")), merge.Status());
        Assert.False(merge.IsAwaiting());
        Assert.Throws<InvalidOperationException>(() => merge.Stop(MergeStopCause.ForgeRefused, "", journaled.Add));
        Assert.Single(journaled);
    }

    [Fact]
    public void JournalsWhyItStopsWithTheForgesWordsThenIsStoppedForGood()
    {
        AutomaticMerge refused = AutomaticMerge.Awaiting(Proposal, Payments, PullRequest, Since);
        AutomaticMerge closed = AutomaticMerge.Awaiting(Proposal, Payments, PullRequest, Since);
        List<Verdict> journaled = [];
        refused.Stop(MergeStopCause.ForgeRefused, "Required status check is expected", journaled.Add);
        closed.Stop(MergeStopCause.PullRequestClosed, null!, journaled.Add);
        Assert.Equal(
        [
            Verdict.AutomaticMergeStopped(new DecisionReason("forge-refused · Required status check is expected")),
            Verdict.AutomaticMergeStopped(new DecisionReason("pull-request-closed")),
        ], journaled);
        Assert.Equal(
            new MergeStatus(MergeState.Stopped, new MergeOutcome(MergeStopCause.ForgeRefused, "Required status check is expected")),
            refused.Status());
        Assert.Throws<InvalidOperationException>(() => refused.Merge(new MergeCommit("9f8e"), journaled.Add));
    }

    [Fact]
    public void TheVerdictOfAMergeIsToldBeforeTheMergeChangesAndKeptAfterwards()
    {
        AutomaticMerge merge = AutomaticMerge.Awaiting(Proposal, Payments, PullRequest, Since);

        Verdict verdict = merge.MergeVerdict(new MergeCommit("9f8e7d6c"));

        Assert.Equal(Verdict.AutomaticallyMerged(new DecisionReason("https://github.com/payments/order-api/pull/42 · 9f8e7d6c")), verdict);
        Assert.True(merge.IsAwaiting());
        merge.Merged(new MergeCommit("9f8e7d6c"));
        Assert.Equal(new MergeStatus(MergeState.Merged, new MergeOutcome(null, "9f8e7d6c")), merge.Status());
        Assert.Throws<InvalidOperationException>(() => merge.MergeVerdict(new MergeCommit("9f8e")));
        Assert.Throws<InvalidOperationException>(() => merge.Merged(new MergeCommit("9f8e")));
    }

    [Fact]
    public void TheVerdictOfAStopIsToldBeforeTheMergeChangesAndKeptAfterwards()
    {
        AutomaticMerge merge = AutomaticMerge.Awaiting(Proposal, Payments, PullRequest, Since);

        Verdict verdict = merge.StopVerdict(MergeStopCause.ForgeRefused, "Required status check is expected");

        Assert.Equal(Verdict.AutomaticMergeStopped(new DecisionReason("forge-refused · Required status check is expected")), verdict);
        Assert.True(merge.IsAwaiting());
        merge.Stopped(MergeStopCause.ForgeRefused, "Required status check is expected");
        Assert.Equal(new MergeStatus(MergeState.Stopped, new MergeOutcome(MergeStopCause.ForgeRefused, "Required status check is expected")),
            merge.Status());
        Assert.Throws<InvalidOperationException>(() => merge.StopVerdict(MergeStopCause.Expired, ""));
        Assert.Throws<InvalidOperationException>(() => merge.Stopped(MergeStopCause.Expired, ""));
    }

    [Fact]
    public void AMergeTheJournalCouldNotKeepStillAwaits()
    {
        AutomaticMerge merge = AutomaticMerge.Awaiting(Proposal, Payments, PullRequest, Since);
        Assert.Throws<InvalidOperationException>(() => merge.Merge(new MergeCommit("9f8e"),
            verdict => throw new InvalidOperationException("journal full")));
        Assert.True(merge.IsAwaiting());
    }

    [Fact]
    public void ACommitHasAnIdentifierAndACauseACode()
    {
        Assert.Throws<ArgumentException>(() => new MergeCommit(" "));
        Assert.Throws<ArgumentException>(() => new MergeCommit(null!));
        Assert.Equal("not-accepted-by-rule", MergeStopCause.NotAcceptedByRule.Code());
    }

    [Fact]
    public void PinsOnlyThePullRequestOfItsNumberAtTheCommitFoundryPushed()
    {
        PullRequestPin pin = PullRequest.Pin();
        Assert.True(pin.Pins("42", "8d2f3b6"));
        Assert.False(pin.Pins("42", "c3d4e5f"), "a commit pushed since");
        Assert.False(pin.Pins("43", "8d2f3b6"), "another pull request from the branch");
        Assert.Throws<ArgumentException>(() => new PullRequestPin(" ", new MergeCommit("8d2f3b6")));
        Assert.Throws<ArgumentException>(() => new PullRequestPin(null!, new MergeCommit("8d2f3b6")));
        Assert.Equal(new Uri("https://github.com/payments/order-api/pull/42"), PullRequest.Address());
        Assert.Equal("head-changed", MergeStopCause.HeadChanged.Code());
    }

    [Fact]
    public void AwaitedLongerThanItsAgeOnlyPastIt()
    {
        AutomaticMerge merge = AutomaticMerge.Awaiting(Proposal, Payments, PullRequest, Since);
        Assert.False(merge.AwaitedLongerThan(TimeSpan.FromDays(7), Since + TimeSpan.FromDays(7)));
        Assert.True(merge.AwaitedLongerThan(TimeSpan.FromDays(7), Since + TimeSpan.FromDays(7) + TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void IsMergingOnceTheRuleAskedTheForgeStillAwaitingItsAnswer()
    {
        AutomaticMerge merge = AutomaticMerge.Awaiting(Proposal, Payments, PullRequest, Since);
        Assert.False(merge.MergeRequested());
        merge.RequestMerge();
        Assert.True(merge.MergeRequested());
        Assert.True(merge.IsAwaiting());
        Assert.Equal(new MergeStatus(MergeState.Merging, new MergeOutcome(null, "")), merge.Status());
        List<Verdict> journaled = [];
        merge.Merge(new MergeCommit("9f8e7d6c"), journaled.Add);
        Assert.False(merge.MergeRequested());
        Assert.Throws<InvalidOperationException>(merge.RequestMerge);
    }
}
