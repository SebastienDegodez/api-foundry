using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: what the automatic acceptance, its cancellation and the automatic merge write down (E4.3, E1.13, PRD §11 Audit):
/// the clock, the team space's decision journal, and the operator log of what a merge leaves to the next retry. It holds no
/// rule and catches nothing: the use cases decide.
/// </summary>
public interface IDecisionJournals
{
    DateTimeOffset Now();

    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The attempt of an automatic merge failed unexpectedly: it awaits the next retry.</summary>
    void NotKept(string proposalId, string? failure);
}
