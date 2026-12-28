using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="DownloadTrafficWorkflowQuery"/> (E3.3, E1.10): the workflow of that id is composed again from the same
/// contract, traffic and correlation; it leaves only when it is built and its document is the one previewed (its SHA-256),
/// else <see cref="ScenarioWorkflowOutdatedException"/>, and only when it passes the checks of E1.10 (<c>DeliveryBlocked</c>).
/// Nothing is written.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class DownloadTrafficWorkflowUseCase(ITrafficWorkflowComposition composition, IAsyncDeliveryChecks checks, IUserAuthorization user)
{
    public async ValueTask<ScenarioWorkflowFile> DownloadAsync(DownloadTrafficWorkflowQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var workflow = (await composition.TrafficAsync(query.TeamSpaceId, query.Contract, query.Correlation, cancellationToken)).Workflows
            .Select(view => view.Workflow)
            .Where(view => view.WorkflowId == query.WorkflowId)
            .Where(view => view.Built)
            .FirstOrDefault(view => ContentDigest.Of(view.Document).Value == query.Previewed) ?? throw new ScenarioWorkflowOutdatedException(query.WorkflowId);
        var delivery = new WorkflowDelivery(workflow, query.Contract);
        var candidate = delivery.Candidate();
        candidate.CheckedWith(new AwaitedChecks(await checks.CheckAsync(candidate, cancellationToken)));
        return new ScenarioWorkflowFile(delivery.FileName(), workflow.Document);
    }
}
