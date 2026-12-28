using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewScenarioWorkflowsQuery"/> (E3.3, E1.10, E3.7): the workflows Test design composes and, for each
/// built one, its file, the SHA-256 of its document and the verdict of the checks of E1.10 on it, as before any delivery,
/// the workflows checked together so that the contract is read once; and, when a built workflow chains a link deduced from
/// the traffic, the addition of those links that Contract governance proposes to the contract, its line diff and the
/// SHA-256 of the patched contract. A link whose target has no plain <c>operationId</c> cannot be written and is refused.
/// Nothing is kept: the downloads compose again from the same uploads and compare the digest.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class PreviewScenarioWorkflowsUseCase(
    IScenarioWorkflowComposition composition,
    IAsyncDeliveryChecks checks,
    IContractLinkProposals links,
    IUserAuthorization user)
{
    public async ValueTask<ScenarioWorkflowsPreview> PreviewAsync(PreviewScenarioWorkflowsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var workflows = await composition.ScenarioAsync(query.TeamSpaceId, query.Contract, query.Features, cancellationToken);
        var built = workflows.Workflows.Where(workflow => workflow.Built).ToList();
        var reports = await checks.CheckEachAsync([.. built.Select(workflow => new WorkflowDelivery(workflow, query.Contract).Candidate())], cancellationToken);
        return new ScenarioWorkflowsPreview(
            workflows,
            Enumerable.Range(0, built.Count).Select(index => Delivery(built[index], reports[index])).ToValueList(),
            (await PatchAsync(query.Contract, workflows.DeducedLinks, cancellationToken)).Preview);
    }

    private async ValueTask<ContractLinksPatch> PatchAsync(
        ContractDocument contract, ValueList<ScenarioWorkflows.DeducedLinkView> deduced, CancellationToken cancellationToken) =>
        ContractLinksPatches.Of(
            contract,
            deduced,
            deduced.Count == 0 ? ProposedContractLinks.Unasked(contract.Content) : await links.ProposeAsync(contract.Content, ContractLinksPatches.Proposable(deduced), cancellationToken));

    private static ScenarioWorkflowsPreview.WorkflowDeliveryView Delivery(ScenarioWorkflows.ScenarioWorkflowView workflow, CheckReport report) =>
        new(workflow.Scenario, workflow.WorkflowId, workflow.File, ContentDigest.Of(workflow.Document).Value, DeliveryVerdict.Of(report));
}
