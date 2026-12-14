using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The decision journal of each team space, an append-only log (E1.13, PRD §11 Audit). Additions only: a reader
/// ignores what it does not know.
/// </summary>
public interface IDecisionJournalGateway
{
    /// <summary>Keeps this decision in the team space's journal.</summary>
    void Record(TeamSpaceId teamSpaceId, ProposalItemDecided decided);

    /// <summary>The decisions the team space's journal holds, in the order they were kept.</summary>
    IReadOnlyList<ProposalItemDecided> Decisions(TeamSpaceId teamSpaceId);

    /// <summary>The asynchronous form of <see cref="Record"/>.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ProposalItemDecided decided, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="Decisions"/>.</summary>
    ValueTask<IReadOnlyList<ProposalItemDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
