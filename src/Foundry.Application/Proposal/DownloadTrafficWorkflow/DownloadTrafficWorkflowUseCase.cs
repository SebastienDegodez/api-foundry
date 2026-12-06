using Foundry.Application.Shared.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="DownloadTrafficWorkflowQuery"/> (E3.3, E1.10): the workflow of that id is composed again from the same
/// contract, traffic and correlation; it leaves only when it is built and its document is the one previewed (its SHA-256),
/// else <see cref="ScenarioWorkflowOutdatedException"/>, and only when it passes the checks of E1.10 (<c>DeliveryBlocked</c>).
/// Nothing is written.
/// </summary>
public sealed class DownloadTrafficWorkflowUseCase(ComposeTrafficWorkflowsUseCase compose, IDeliveryChecks checks)
{
    public ScenarioWorkflowFile Download(DownloadTrafficWorkflowQuery query)
    {
        var workflow = compose.Compose(new ComposeTrafficWorkflowsQuery(query.TeamSpaceId, query.Contract, query.Correlation)).Workflows
            .Select(view => view.Workflow)
            .Where(view => view.WorkflowId == query.WorkflowId)
            .Where(view => view.Built)
            .FirstOrDefault(view => ContractCorrections.Digest(view.Document) == query.Previewed) ?? throw new ScenarioWorkflowOutdatedException(query.WorkflowId);
        var delivery = new WorkflowDelivery(workflow, query.Contract);
        delivery.Candidate().CheckedWith(checks);
        return new ScenarioWorkflowFile(delivery.FileName(), workflow.Document);
    }
}
