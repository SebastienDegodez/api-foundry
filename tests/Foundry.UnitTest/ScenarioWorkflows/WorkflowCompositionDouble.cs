using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using ComposedScenarios = Foundry.Application.Shared.Design.ScenarioWorkflows;
using ComposedTraffic = Foundry.Application.Shared.Design.TrafficWorkflows;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// Proposal's port <see cref="IWorkflowComposition"/> answered by Test design's compositions themselves, without the published
/// translation of its adapter: the bindings read what Test design composes. A side that is not given is never asked.
/// </summary>
internal sealed class WorkflowCompositionDouble(ScenarioWorkflowsOfDesign? scenarios, TrafficWorkflowsOfDesign? traffic) : IWorkflowComposition
{
    public ComposedScenarios Scenario(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features) =>
        (scenarios ?? throw new InvalidOperationException("No scenario composition given.")).Compose(teamSpaceId, contract, features);

    public ComposedTraffic Traffic(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation) =>
        (traffic ?? throw new InvalidOperationException("No traffic composition given.")).Compose(teamSpaceId, contract, correlation);
}
