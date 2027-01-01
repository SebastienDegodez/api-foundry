using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Loads and saves a proposal within its team space (P-I4).</summary>
public interface IProposalRepository
{
    /// <summary>The proposal of this identifier in the team space; none when the team space holds none.</summary>
    ValueTask<Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Saves the proposal in its team space.</summary>
    ValueTask SaveAsync(Proposal proposal, CancellationToken cancellationToken);

    /// <summary>Removes the proposal of this identifier from the team space; nothing when the team space holds none.</summary>
    ValueTask RemoveAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Every proposal of the team space.</summary>
    ValueTask<IReadOnlyList<Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
