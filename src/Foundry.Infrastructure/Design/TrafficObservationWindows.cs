using Foundry.Application.Design;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IObservationWindows"/> answered by Traffic observation's open host service
/// <see cref="RetrieveObservationWindowUseCase"/> (E2.18, §11 Données): the read is delegated to it.
/// </summary>
public sealed class TrafficObservationWindows(RetrieveObservationWindowUseCase window) : IObservationWindows
{
    public ObservationWindow Of(TeamSpaceId teamSpaceId) => window.Retrieve(teamSpaceId);
}
