using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Traffic;

/// <summary>
/// Open host service of Traffic observation: the exchanges this team space received and still keeps, in arrival order
/// (E2.3, E2.7, §11 Données): those of this team space only (§11 Isolation), those its retention still keeps, as plain
/// records: no type of <c>Foundry.Domain.Traffic</c> leaves Traffic observation. A count reads them from a position, those
/// received after the last reception it counted, each with its reception time, so that it counts each exchange once
/// (FR-102, FR-103). The reads are those of <see cref="IObservedTraffic"/>.
/// </summary>
public sealed class ListObservedExchangesUseCase(IObservedTraffic traffic)
{
    public IReadOnlyList<ObservedExchange> List(TeamSpaceId teamSpaceId) => traffic.List(teamSpaceId);

    /// <summary>
    /// The exchanges the team space keeps that it received after the last reception a count counted, every one without
    /// any, in arrival order, each with its reception.
    /// </summary>
    public IReadOnlyList<ReceivedExchange> ReceivedAfter(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted) =>
        traffic.ReceivedAfter(teamSpaceId, lastCounted);

    /// <summary>The oldest reception the team space's retention still keeps (§11 Données).</summary>
    public DateTimeOffset OldestKept(TeamSpaceId teamSpaceId) => traffic.OldestKept(teamSpaceId);

    /// <summary>The team spaces that keep traffic.</summary>
    public IReadOnlySet<TeamSpaceId> TeamSpaces() => traffic.TeamSpaces();
}
