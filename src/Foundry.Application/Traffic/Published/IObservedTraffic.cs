using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Traffic.Published;

/// <summary>
/// Published query interface of Traffic observation (E2.3, E2.7, E2.18, FR-102, FR-103, §11 Données): the exchanges a team
/// space keeps, each with its reception, and the window they cover, as plain records. The sync members serve the sync
/// downstream ports until the contract leaf; the async twins serve the async callers. Implemented by TrafficObservations
/// of Traffic observation.
/// </summary>
public interface IObservedTraffic
{
    /// <summary>The exchanges the team space keeps, in arrival order.</summary>
    IReadOnlyList<ObservedExchange> List(TeamSpaceId teamSpaceId);

    /// <summary>The exchanges the team space keeps received after the last reception a count counted, each with its reception.</summary>
    IReadOnlyList<ReceivedExchange> ReceivedAfter(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted);

    /// <summary>The oldest reception the team space's retention still keeps.</summary>
    DateTimeOffset OldestKept(TeamSpaceId teamSpaceId);

    /// <summary>The team spaces that keep traffic.</summary>
    IReadOnlySet<TeamSpaceId> TeamSpaces();

    /// <summary>The window the traffic the team space keeps covers (E2.18, §11 Données).</summary>
    ObservationWindow Window(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="List"/>.</summary>
    ValueTask<IReadOnlyList<ObservedExchange>> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ReceivedAfter"/>.</summary>
    ValueTask<IReadOnlyList<ReceivedExchange>> ReceivedAfterAsync(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="OldestKept"/>.</summary>
    ValueTask<DateTimeOffset> OldestKeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="TeamSpaces"/>.</summary>
    ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Window"/>.</summary>
    ValueTask<ObservationWindow> WindowAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
