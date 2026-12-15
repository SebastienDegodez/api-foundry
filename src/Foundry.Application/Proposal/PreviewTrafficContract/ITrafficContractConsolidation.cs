using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the OpenAPI document consolidated from the traffic of one flow without contract (E2.4, PRD §8), as Proposal and
/// decision previews and delivers it, the flow named by its <c>service.name</c> as observed. Its adapter in Infrastructure
/// calls Test design's published interface and translates its record; it refuses a flow bound to a contract
/// (<see cref="ProposedFlowBoundException"/>) and a flow the team space never observed
/// (<see cref="ProposedFlowNotFoundException"/>). Reads only.
/// </summary>
public interface ITrafficContractConsolidation
{
    ValueTask<ConsolidatedContractViewModel> ConsolidateAsync(TeamSpaceId teamSpaceId, string flow, CancellationToken cancellationToken);
}
