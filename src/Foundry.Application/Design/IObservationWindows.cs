using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the window the traffic a team space keeps covers (E2.18, §11 Données), read by Test design's contract coverage. Test
/// design reads no retention or exchange log itself: the composition root answers it through Traffic observation's
/// <see cref="IObservedTraffic"/>. Holds only the read Test design makes.
/// </summary>
public interface IObservationWindows
{
    /// <summary>The window the traffic the team space keeps covers.</summary>
    ValueTask<ObservationWindow> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
