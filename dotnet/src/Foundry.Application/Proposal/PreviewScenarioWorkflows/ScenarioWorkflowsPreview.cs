using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read Model: the workflows of the scenarios and, for each built one, its file, the SHA-256 of its document (what the
/// download must still hold) and the verdict of the checks of E1.10 (E3.3), and the addition of <c>links</c> proposed to the
/// contract for the links deduced from traffic (E3.7).
/// </summary>
public sealed record ScenarioWorkflowsPreview(ScenarioWorkflows Workflows, ValueList<ScenarioWorkflowsPreview.WorkflowDeliveryView> Deliveries, ContractLinksPreview Links)
{
    /// <summary>The delivery of one built workflow, by its id (unique in the request) and its scenario's reference.</summary>
    public sealed record WorkflowDeliveryView(string Scenario, string WorkflowId, string File, string Digest, DeliveryVerdict Checks);
}
