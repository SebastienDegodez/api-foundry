using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Design;

/// <summary>
/// Port, read only: the answers the AI gap filling of one proposal resolved for its gaps (E4.4, E4.5, E1.7), as the command
/// that filled them kept them (<see cref="IKeptGapAnswers"/>). A proposal whose gaps were never filled, or whose answers are
/// no longer held, has none: its design stands without AI.
/// </summary>
public interface IGapAnswersOfProposal
{
    /// <summary>The answers resolved for this proposal, in the order of its gaps; none when none is held. It changes nothing.</summary>
    ValueTask<IReadOnlyList<AnsweredGap>> OfAsync(ProposalId proposalId, CancellationToken cancellationToken);
}
