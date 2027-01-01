using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractEvolutions;

/// <summary>A decision on an evolution is final, whoever asks the aggregate for another (FR-204).</summary>
public sealed class ContractEvolutionTest
{
    private static readonly DecidingTeam Ines = new(new TeamSpaceId("payments-team"), new DecisionStamp(new Reviewer("Inès"), DateTimeOffset.UnixEpoch));
    private static readonly PullRequestAddress PullRequest = new("https://github.com/payments/apis/pull/1");

    [Fact]
    public void Once_accepted_it_is_neither_accepted_nor_rejected_again()
    {
        var evolution = InReview();
        evolution.Accept(Ines, PullRequest);

        Assert.Throws<EvolutionAlreadyDecidedException>(() => evolution.Reject(Ines, DecisionReason.None()));
        Assert.Throws<EvolutionAlreadyDecidedException>(() => evolution.Accept(Ines, PullRequest));
        Assert.Equal(EvolutionState.PullRequestOpened, evolution.State);
    }

    private static ContractEvolution InReview() => ContractEvolution.Propose(
        new EvolutionId(new string('0', 64)),
        new FiledEvolution(new EvolutionAuthor(new TeamSpaceId("checkout-team"), new ProposingAgent("Karim", "claude-code")), DateTimeOffset.UnixEpoch),
        new EvolutionSubject(ApiIdentity.Of("acme-payments", "2.3.0"), new EvolutionRationale("double debits", [])));
}
