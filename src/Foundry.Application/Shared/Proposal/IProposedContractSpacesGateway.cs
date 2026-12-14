using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Proposal;

/// <summary>
/// Port: the team spaces whose contracts proposed from traffic a store keeps (FR-107), so that a reading of the whole
/// instance, the catalogue's, asks each of them through <see cref="Foundry.Domain.Proposal.IProposedContractRepository"/>,
/// which reads one team space at a time (P-I4). Kept in Application: it serves the published query
/// <c>Proposal.Published.IProposedApis</c> only, never a command of the aggregate.
/// </summary>
public interface IProposedContractSpacesGateway
{
    /// <summary>The team spaces holding proposed contracts, in a stable order.</summary>
    IReadOnlyList<TeamSpaceId> TeamSpaces();

    /// <summary>The async twin of <see cref="TeamSpaces"/>: the same team spaces, read without blocking.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);
}
