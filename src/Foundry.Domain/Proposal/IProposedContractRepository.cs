using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Loads and keeps the proposed contracts of a team space, never another team space's (P-I4, FR-107).</summary>
public interface IProposedContractRepository
{
    /// <summary>Finds the proposed contract, or none.</summary>
    ValueTask<ProposedContract?> FindAsync(ProposedContractId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Keeps the proposed contract.</summary>
    ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken);

    /// <summary>Every proposed contract of the team space.</summary>
    ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
