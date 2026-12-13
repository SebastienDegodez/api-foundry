using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the window the traffic a team space keeps covers (E2.18, §11 Données), read by Test design's contract coverage. Test
/// design reads no retention or exchange log itself: the composition root answers it through Traffic observation's
/// <c>RetrieveObservationWindowUseCase</c>. Holds only the read Test design makes.
/// </summary>
public interface IObservationWindows
{
    ObservationWindow Of(TeamSpaceId teamSpaceId);
}
