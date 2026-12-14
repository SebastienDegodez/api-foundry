using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The decision journal of each team space, an append-only log (E1.13, PRD §11 Audit). Additions only: a reader
/// ignores what it does not know.
/// </summary>
public interface IDecisionJournalGateway
{


    /// <summary>Appends the decision to the journal of the team space.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken);

    /// <summary>The decisions of the team space, in the order they were appended.</summary>
    ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
