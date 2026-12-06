using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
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
/// </summary>
public sealed class PreviewScenarioWorkflowsUseCase(
    ComposeScenarioWorkflowsUseCase compose,
    IDeliveryChecks checks,
    ProposeContractLinksUseCase links)
{
    public ScenarioWorkflowsPreview Preview(PreviewScenarioWorkflowsQuery query)
    {
        var workflows = Workflows(query.TeamSpaceId, query.Contract, query.Features);
        var built = workflows.Workflows.Where(workflow => workflow.Built).ToList();
        var reports = checks.CheckEach([.. built.Select(workflow => new WorkflowDelivery(workflow, query.Contract).Candidate())]);
        return new ScenarioWorkflowsPreview(
            workflows,
            Enumerable.Range(0, built.Count).Select(index => Delivery(built[index], reports[index])).ToValueList(),
            Patch(query.Contract, workflows.DeducedLinks).Preview);
    }

    internal ScenarioWorkflows Workflows(TeamSpaceId teamSpaceId, ContractDocument contract, ValueList<FeatureDocument> features) =>
        compose.Compose(new ComposeScenarioWorkflowsQuery(teamSpaceId, contract, features));

    /// <summary>The links added to the contract; none when no link is deduced.</summary>
    internal ContractLinksPatch Patch(ContractDocument contract, IReadOnlyList<ScenarioWorkflows.DeducedLinkView> deduced)
    {
        if (deduced.Count == 0)
        {
            return new ContractLinksPatch(ContractLinksPreview.None(), contract.Content);
        }

        var named = deduced.Where(link => link.TargetId.Length != 0).ToList();
        var proposal = links.Propose(new ProposeContractLinksQuery(contract.Content, named.Select(Proposed).ToValueList()));
        bool Refused(ScenarioWorkflows.DeducedLinkView link) => link.TargetId.Length == 0 || proposal.Refused.Contains(Proposed(link));
        var added = deduced.Where(link => !Refused(link)).ToList();
        var revised = added.Count == 0 ? contract.Content : proposal.Revised;
        var differences = new FileRevision(contract.Content, revised).Differences();
        return new ContractLinksPatch(
            new ContractLinksPreview(
                contract.Name,
                added.ToValueList(),
                deduced.Where(Refused).ToValueList(),
                differences.Added(),
                differences.Removed(),
                added.Count == 0
                    ? []
                    : differences.Stream().Select(line => new DeliveryPreviewViewModel.DiffLine(Enum.Parse<DeliveryPreviewViewModel.LineKind>(line.Change.ToString()), line.Text)).ToValueList(),
                added.Count == 0 ? string.Empty : ContractCorrections.Digest(revised)),
            revised);
    }

    private static ProposedLinkView Proposed(ScenarioWorkflows.DeducedLinkView link) =>
        new(
            link.Operation,
            link.Status,
            link.TargetId,
            link.TargetId,
            link.Parameters.Select(parameter => new ProposedLinkView.ParameterView(parameter.Name, parameter.Expression)).ToValueList(),
            link.Calls);

    private static ScenarioWorkflowsPreview.WorkflowDeliveryView Delivery(ScenarioWorkflows.ScenarioWorkflowView workflow, CheckReport report) =>
        new(workflow.Scenario, workflow.WorkflowId, workflow.File, ContractCorrections.Digest(workflow.Document), DeliveryVerdict.Of(report));
}
