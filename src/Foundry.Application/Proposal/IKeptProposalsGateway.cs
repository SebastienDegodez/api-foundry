using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the proposals a store keeps beyond the process, as their retention sees them (EP-008-S06, PRD §11 Données, H3):
/// which team spaces hold some, and forgetting those first submitted before a time.
/// </summary>
public interface IKeptProposalsGateway
{


    /// <summary>The asynchronous form of <see cref="TeamSpaces"/>.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="ForgetSubmittedBefore"/>.</summary>
    ValueTask ForgetSubmittedBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken);
}
