using Foundry.UnitTest.Authorization;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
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
    public async Task TheSubmissionFollowsTheRuleOfTheTeamOnceItIsCommitted()
    {
        List<string> followed = [];
        SubmitProposalUseCase submit = new(new InMemoryProposalRepository(),
            (_, _) =>
            {
                followed.Add("async");
                return Task.CompletedTask;
            }, ISubmissionLog.Silent, Contributor.OfTheTeam);

        await submit.HandleAsync(Command(), TestContext.Current.CancellationToken);

        Assert.Equal(["async"], followed);
    }

    [Fact]
    public async Task ARuleThatFailsAfterTheAsynchronousSubmissionIsLoggedAndTheSubmissionStands()
    {
        InMemoryProposalRepository proposals = new();
        CollectedSubmissionLog log = new();
        SubmitProposalUseCase submit = new(proposals,
            (_, _) => throw new InvalidOperationException("journal full"), log, Contributor.OfTheTeam);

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
        SubmitProposalUseCase submit = new(proposals, async (_, token) =>
        {
            await cancelled.CancelAsync();
            token.ThrowIfCancellationRequested();
        }, log, Contributor.OfTheTeam);

        await submit.HandleAsync(Command(), cancelled.Token);

        Assert.Single(log.Failures);
        Assert.NotNull(proposals.Find(Submitted, Payments));
    }

    [Fact]
    public async Task TheWithdrawalIsReadBackOnlyWhenTheCancellationCommittedIt()
    {
        InMemoryProposalRepository proposals = new();
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(Command(), TestContext.Current.CancellationToken);
        RetrieveWithdrawalUseCase retrieve = new(proposals, Contributor.OfTheTeam);
        CancellationToken token = TestContext.Current.CancellationToken;

        Assert.Equal(Submitted, await retrieve.HandleAsync(new RetrieveWithdrawalQuery(Payments, Submitted), token));
        Assert.Null(await retrieve.HandleAsync(new RetrieveWithdrawalQuery(Payments, new ProposalId("withdrawal")), token));
    }

    private static SubmitProposalCommand Command() =>
        new(Submitted, Payments, "Order API", "1.3", "order-api-1.3",
            [new SubmittedFile("examples/order-api-1.3.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(new OperationKey("POST /orders"), "order 1", "nominal")]);

    private sealed class CollectedSubmissionLog : ISubmissionLog
    {
        public List<string> Failures { get; } = [];

        public void RuleCouldNotAccept(string proposalId, Exception failure) => Failures.Add(proposalId + ": " + failure.Message);
    }
}
