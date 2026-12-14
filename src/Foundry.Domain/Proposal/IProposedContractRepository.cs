using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Loads and keeps the proposed contracts of a team space, never another team space's (P-I4, FR-107).</summary>
public interface IProposedContractRepository
{


    IReadOnlyList<ProposedContract> AllIn(TeamSpaceId teamSpaceId);

    /// <summary>The asynchronous form of <see cref="Find"/>.</summary>
    ValueTask<ProposedContract?> FindAsync(ProposedContractId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="Save"/>.</summary>
    ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="AllIn"/>.</summary>
    ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
