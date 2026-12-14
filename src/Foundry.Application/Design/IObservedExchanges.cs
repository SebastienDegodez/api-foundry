using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the exchanges Traffic observation kept (E2.3, E2.7, FR-102, FR-103, §11 Données), read by Test design. Test design
/// reads no exchange log itself: the composition root answers it through Traffic observation's
/// <see cref="IObservedTraffic"/>. Holds only the reads Test design makes.
/// </summary>
public interface IObservedExchanges
{
    /// <summary>The exchanges the team space keeps.</summary>
    IReadOnlyList<ObservedExchange> List(TeamSpaceId teamSpaceId);

    /// <summary>The exchanges the team space keeps received after the last reception a count counted, each with its reception.</summary>
    IReadOnlyList<ReceivedExchange> ReceivedAfter(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted);

    /// <summary>The oldest reception the team space's retention still keeps.</summary>
    DateTimeOffset OldestKept(TeamSpaceId teamSpaceId);

    /// <summary>The team spaces that keep traffic.</summary>
    IReadOnlySet<TeamSpaceId> TeamSpaces();

    /// <summary>Async twin of <see cref="List"/>.</summary>
    ValueTask<IReadOnlyList<ObservedExchange>> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="ReceivedAfter"/>.</summary>
    ValueTask<IReadOnlyList<ReceivedExchange>> ReceivedAfterAsync(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="OldestKept"/>.</summary>
    ValueTask<DateTimeOffset> OldestKeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="TeamSpaces"/>.</summary>
    ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);
}
