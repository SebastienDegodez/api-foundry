using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Loads and keeps the proposed contracts of a team space, never another team space's (P-I4, FR-107).</summary>
public interface IProposedContractRepository
{
    ProposedContract? Find(ProposedContractId id, TeamSpaceId teamSpaceId);

    /// <summary>
    /// Keeps the proposed contract: a new one is written only when none of its identity is kept (never overwriting it), a
    /// decided one replaces the one it was found as.
    /// </summary>
    void Save(ProposedContract contract);

    IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId);

    /// <summary>The asynchronous form of <see cref="Find"/>.</summary>
    ValueTask<ProposedContract?> FindAsync(ProposedContractId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="Save"/>.</summary>
    ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="AllIn"/>.</summary>
    ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
