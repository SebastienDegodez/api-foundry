using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewTrafficWorkflowsQuery"/> (E3.1, E3.3, E1.10): the workflows Test design composes from the
/// journeys the traffic correlates and, for each built one, its file, the SHA-256 of its document and the verdict of the
/// checks of E1.10 on it, as for a scenario's workflow, checked together so that the contract is read once. Nothing is
/// kept: the download composes again and compares the digest.
/// </summary>
public sealed class PreviewTrafficWorkflowsUseCase(ITrafficWorkflowComposition composition, IAsyncDeliveryChecks checks)
{
    public async ValueTask<TrafficWorkflowsPreview> PreviewAsync(PreviewTrafficWorkflowsQuery query, CancellationToken cancellationToken)
    {
        var workflows = await composition.TrafficAsync(query.TeamSpaceId, query.Contract, query.Correlation, cancellationToken);
        var built = workflows.Workflows.Select(view => view.Workflow).Where(workflow => workflow.Built).ToList();
        var reports = await checks.CheckEachAsync([.. built.Select(workflow => new WorkflowDelivery(workflow, query.Contract).Candidate())], cancellationToken);
        return new TrafficWorkflowsPreview(workflows, built.Zip(reports, Delivery).ToValueList());
    }

    private static ScenarioWorkflowsPreview.WorkflowDeliveryView Delivery(ScenarioWorkflows.ScenarioWorkflowView workflow, CheckReport report) =>
        new(workflow.Scenario, workflow.WorkflowId, workflow.File, ContentDigest.Of(workflow.Document).Value, DeliveryVerdict.Of(report));
}
