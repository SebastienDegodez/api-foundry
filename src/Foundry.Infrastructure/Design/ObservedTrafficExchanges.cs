using Foundry.Application.Design;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IObservedExchanges"/> answered by Traffic observation's open host service
/// <see cref="ListObservedExchangesUseCase"/> (E2.3, E2.7, FR-102, FR-103): each read is delegated to it.
/// </summary>
public sealed class ObservedTrafficExchanges(ListObservedExchangesUseCase exchanges) : IObservedExchanges
{
    public IReadOnlyList<ObservedExchange> List(TeamSpaceId teamSpaceId) => exchanges.List(teamSpaceId);

    public IReadOnlyList<ReceivedExchange> ReceivedAfter(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted) =>
        exchanges.ReceivedAfter(teamSpaceId, lastCounted);

    public DateTimeOffset OldestKept(TeamSpaceId teamSpaceId) => exchanges.OldestKept(teamSpaceId);

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => exchanges.TeamSpaces();
}
