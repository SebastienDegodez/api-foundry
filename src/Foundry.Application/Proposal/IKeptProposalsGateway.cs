using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the proposals a store keeps beyond the process, as their retention sees them (EP-008-S06, PRD §11 Données, H3):
/// which team spaces hold some, and forgetting those first submitted before a time.
/// </summary>
public interface IKeptProposalsGateway
{


    /// <summary>The team spaces that hold proposals.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);

    /// <summary>Forgets the proposals of the team space first submitted before <paramref name="oldestKept"/>.</summary>
    ValueTask ForgetSubmittedBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken);
}
