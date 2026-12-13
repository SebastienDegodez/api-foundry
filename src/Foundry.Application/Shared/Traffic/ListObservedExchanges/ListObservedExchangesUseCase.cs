using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Traffic;

/// <summary>
/// Open host service of Traffic observation: the exchanges this team space received and still keeps, in arrival order
/// (E2.3, E2.7, §11 Données): those of this team space only (§11 Isolation), those its retention still keeps, as plain
/// records: no type of <c>Foundry.Domain.Traffic</c> leaves Traffic observation. The read is that of <see cref="IObservedTraffic"/>.
/// </summary>
public sealed class ListObservedExchangesUseCase(IObservedTraffic traffic)
{
    public IReadOnlyList<ObservedExchange> List(TeamSpaceId teamSpaceId) => traffic.List(teamSpaceId);
}
