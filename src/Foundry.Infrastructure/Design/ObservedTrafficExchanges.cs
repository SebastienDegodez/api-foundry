using Foundry.Application.Design;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IObservedExchanges"/> answered by Traffic observation's published query
/// <see cref="IObservedTraffic"/> (E2.3, E2.7, FR-102, FR-103): each read is delegated to it.
/// </summary>
public sealed class ObservedTrafficExchanges(IObservedTraffic traffic) : IObservedExchanges
{
    public IReadOnlyList<ObservedExchange> List(TeamSpaceId teamSpaceId) => traffic.List(teamSpaceId);

    public IReadOnlyList<ReceivedExchange> ReceivedAfter(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted) =>
        traffic.ReceivedAfter(teamSpaceId, lastCounted);

    public DateTimeOffset OldestKept(TeamSpaceId teamSpaceId) => traffic.OldestKept(teamSpaceId);

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => traffic.TeamSpaces();
}
