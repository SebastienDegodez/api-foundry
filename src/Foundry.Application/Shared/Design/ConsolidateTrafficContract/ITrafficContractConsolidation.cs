namespace Foundry.Application.Shared.Design;

/// <summary>
/// Test design's open host service (E2.4, PRD §8): the OpenAPI document consolidated from the traffic of one flow without
/// contract, as Proposal and decision previews and delivers it. Implemented by Test design's
/// <c>ConsolidateTrafficContractUseCase</c>; refuses a flow bound to a contract (<see cref="TrafficFlowBoundException"/>)
/// and a flow the team space never observed (<see cref="TrafficFlowNotFoundException"/>). Reads only. The async twin is the
/// one an async use case awaits; the synchronous member stays for the callers that are synchronous.
/// </summary>
public interface ITrafficContractConsolidation
{
    ConsolidatedContractViewModel Consolidate(ConsolidateTrafficContractQuery query);

    /// <summary>The async twin of <see cref="Consolidate"/>: the same document, the same refusals.</summary>
    ValueTask<ConsolidatedContractViewModel> ConsolidateAsync(ConsolidateTrafficContractQuery query, CancellationToken cancellationToken);
}
