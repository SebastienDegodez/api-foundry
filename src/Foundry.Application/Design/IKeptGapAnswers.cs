using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Design;

/// <summary>
/// Port: keeps, for the proposal of the request, the answers its gap filling resolved (E4.4, E4.5), so that the generation
/// that follows in the same request designs the examples from them and from no other request's: the AI outputs are shared
/// per team space, provider and API, the proposal's own answers are not.
/// </summary>
public interface IKeptGapAnswers
{
    /// <summary>Keeps these answers for this proposal, for a limited time.</summary>
    ValueTask KeepAsync(ProposalId proposalId, IReadOnlyList<AnsweredGap> answers, CancellationToken cancellationToken);
}
