using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (E2.4, PRD §8): the OpenAPI document consolidated from the traffic of one flow of
/// the team space that has no contract, the flow named by its <c>service.name</c> as observed. Refuses a flow bound to a
/// contract (<see cref="TrafficFlowBoundException"/>) and a flow the team space never observed
/// (<see cref="TrafficFlowNotFoundException"/>). Reads only. Implemented by <see cref="TrafficContractsOfDesign"/>.
/// </summary>
public interface IDesignTrafficContracts
{
    ValueTask<PublishedConsolidatedContract> ConsolidateAsync(TeamSpaceId teamSpaceId, string flowName, CancellationToken cancellationToken);
}
