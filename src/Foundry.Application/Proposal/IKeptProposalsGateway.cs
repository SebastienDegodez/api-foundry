using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the proposals a store keeps beyond the process, as their retention sees them (EP-008-S06, PRD §11 Données, H3):
/// which team spaces hold some, and forgetting those first submitted before a time.
/// </summary>
public interface IKeptProposalsGateway
{
    /// <summary>The team spaces holding proposals, in a stable order.</summary>
    IReadOnlyList<TeamSpaceId> TeamSpaces();

    /// <summary>
    /// Forgets the proposals of that team space first submitted strictly before that time; one submitted exactly at it is
    /// kept. The decision journal keeps what was decided on them (§11 Audit).
    /// </summary>
    void ForgetSubmittedBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept);

    /// <summary>The asynchronous form of <see cref="TeamSpaces"/>.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="ForgetSubmittedBefore"/>.</summary>
    ValueTask ForgetSubmittedBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken);
}
