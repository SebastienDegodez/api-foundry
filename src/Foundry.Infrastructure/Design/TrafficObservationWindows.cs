using Foundry.Application.Design;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IObservationWindows"/> answered by Traffic observation's published query
/// <see cref="IObservedTraffic"/> (E2.18, §11 Données): the read is delegated to it.
/// </summary>
internal sealed class TrafficObservationWindows(IObservedTraffic traffic) : IObservationWindows
{
    public ValueTask<ObservationWindow> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        traffic.WindowAsync(teamSpaceId, cancellationToken);
}
