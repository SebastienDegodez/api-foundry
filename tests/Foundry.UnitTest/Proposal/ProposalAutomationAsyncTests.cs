using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

using AutomaticMerge = Foundry.Domain.Proposal.AutomaticMerge;

/// <summary>
/// The asynchronous paths of the automation of proposals (E4.3) that no scenario of the features reads: the team's rule
/// after a submission, the automatic merges kept, the withdrawal read back.
/// </summary>
public sealed class ProposalAutomationAsyncTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Submitted = new("order-api-1.3");

    [Fact]
    public async Task TheAsynchronousSubmissionFollowsTheAsynchronousRuleAndTheSynchronousOneTheSynchronousRule()
    {
        List<string> followed = [];
        SubmitProposalUseCase submit = new(new InMemoryProposalRepository(), _ => followed.Add("sync"),
            (_, _) =>
            {
                followed.Add("async");
                return Task.CompletedTask;
            }, ISubmissionLog.Silent);

        await submit.HandleAsync(Command(), TestContext.Current.CancellationToken);
        submit.Handle(Command());

        Assert.Equal(["async", "sync"], followed);
    }

    [Fact]
    public async Task ARuleThatFailsAfterTheAsynchronousSubmissionIsLoggedAndTheSubmissionStands()
    {
        InMemoryProposalRepository proposals = new();
        CollectedSubmissionLog log = new();
        SubmitProposalUseCase submit = new(proposals, _ => { },
            (_, _) => throw new InvalidOperationException("journal full"), log);

        await submit.HandleAsync(Command(), TestContext.Current.CancellationToken);

        Assert.Equal([Submitted.Value + ": journal full"], log.Failures);
        Assert.NotNull(proposals.Find(Submitted, Payments));
    }

    [Fact]
    public async Task ACancellationOfTheCallerAfterTheCommitLeavesTheSubmissionStanding()
    {
        using CancellationTokenSource cancelled = new();
        CollectedSubmissionLog log = new();
        InMemoryProposalRepository proposals = new();
        SubmitProposalUseCase submit = new(proposals, _ => { }, async (_, token) =>
        {
            await cancelled.CancelAsync();
            token.ThrowIfCancellationRequested();
        }, log);

        await submit.HandleAsync(Command(), cancelled.Token);

        Assert.Single(log.Failures);
        Assert.NotNull(proposals.Find(Submitted, Payments));
    }

    [Fact]
    public async Task TheAutomaticMergesAreKeptFoundAndListedAsynchronously()
    {
        InMemoryAutomaticMerges merges = new();
        PullRequestLocation pullRequest = new(
            new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), new BranchName("foundry/order-api-1.3")),
            new Uri("https://github.com/payments/order-api/pull/42"), new PullRequestPin("42", new MergeCommit("8d2f3b6")));
        AutomaticMerge awaiting = AutomaticMerge.Awaiting(Submitted, Payments, pullRequest, DateTimeOffset.UnixEpoch);
        AutomaticMerge merged = AutomaticMerge.Awaiting(new ProposalId("other"), Payments, pullRequest, DateTimeOffset.UnixEpoch);
        merged.Merge(new MergeCommit("9f8e7d6"), _ => { });
        CancellationToken token = TestContext.Current.CancellationToken;

        await merges.SaveAsync(awaiting, token);
        await merges.SaveAsync(merged, token);

        Assert.Same(awaiting, await merges.FindAsync(Submitted, Payments, token));
        Assert.Null(await merges.FindAsync(Submitted, new TeamSpaceId("claims-team"), token));
        Assert.Equal([awaiting], await merges.AwaitingAsync(token));
    }

    [Fact]
    public async Task TheAutomaticMergesDoNothingOnceTheCallerCancelled()
    {
        InMemoryAutomaticMerges merges = new();
        using CancellationTokenSource cancelled = new();
        await cancelled.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await merges.FindAsync(Submitted, Payments, cancelled.Token));
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await merges.AwaitingAsync(cancelled.Token));
    }

    [Fact]
    public async Task TheWithdrawalIsReadBackOnlyWhenTheCancellationCommittedIt()
    {
        InMemoryProposalRepository proposals = new();
        new SubmitProposalUseCase(proposals).Handle(Command());
        RetrieveWithdrawalUseCase retrieve = new(proposals);
        CancellationToken token = TestContext.Current.CancellationToken;

        Assert.Equal(Submitted, await retrieve.HandleAsync(new RetrieveWithdrawalQuery(Payments, Submitted), token));
        Assert.Null(await retrieve.HandleAsync(new RetrieveWithdrawalQuery(Payments, new ProposalId("withdrawal")), token));
    }

    private static SubmitProposalCommand Command() =>
        new(Submitted.Value, Payments, "Order API", "1.3", "order-api-1.3",
            [new SubmittedFile("examples/order-api-1.3.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(new OperationKey("POST /orders"), "order 1", "nominal")]);

    private sealed class CollectedSubmissionLog : ISubmissionLog
    {
        public List<string> Failures { get; } = [];

        public void RuleCouldNotAccept(string proposalId, Exception failure) => Failures.Add(proposalId + ": " + failure.Message);
    }
}
