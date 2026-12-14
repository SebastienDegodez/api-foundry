using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The view of the links added to a contract (E3.7): the decision is the domain's, <see cref="LinkCandidates"/>.</summary>
internal static class ContractLinksPatches
{
    /// <summary>The links of the deduced ones that can be written, as Contract governance is asked about them.</summary>
    internal static ValueList<ProposedContractLink> Proposable(ValueList<ScenarioWorkflows.DeducedLinkView> deduced) =>
        deduced.Where(link => !new LinkCandidate(link.TargetId, false).IsRefused()).Select(Proposed).ToValueList();

    /// <summary>
    /// The links added to the contract as the preview shows them; none when no link is deduced. The refusals and the text
    /// kept are decided by <see cref="LinkCandidates"/>; this maps them to the views.
    /// </summary>
    internal static ContractLinksPatch Of(ContractDocument contract, ValueList<ScenarioWorkflows.DeducedLinkView> deduced, ProposedContractLinks proposal)
    {
        if (deduced.Count == 0)
        {
            return new ContractLinksPatch(ContractLinksPreview.None(), contract.Content);
        }

        var decision = new LinkCandidates(deduced.Select(link => new LinkCandidate(link.TargetId, proposal.Refused.Contains(Proposed(link)))).ToValueList());
        var marked = deduced.Zip(decision.Refusals(), (link, refused) => (link, refused)).ToList();
        var added = marked.Where(mark => !mark.refused).Select(mark => mark.link).ToValueList();
        var revised = decision.Revised(contract.Content, proposal.Revised);
        var differences = new FileRevision(contract.Content, revised).Differences();
        return new ContractLinksPatch(
            new ContractLinksPreview(
                contract.Name,
                added,
                marked.Where(mark => mark.refused).Select(mark => mark.link).ToValueList(),
                differences.Added(),
                differences.Removed(),
                decision.AddsNothing()
                    ? []
                    : differences.Stream().Select(line => new DeliveryPreviewViewModel.DiffLine(Enum.Parse<DeliveryPreviewViewModel.LineKind>(line.Change.ToString()), line.Text)).ToValueList(),
                decision.AddsNothing() ? string.Empty : ContentDigest.Of(revised).Value),
            revised);
    }

    private static ProposedContractLink Proposed(ScenarioWorkflows.DeducedLinkView link) =>
        new(
            link.Operation,
            link.Status,
            link.TargetId,
            link.TargetId,
            link.Parameters.Select(parameter => new ProposedContractLink.Parameter(parameter.Name, parameter.Expression)).ToValueList(),
            link.Calls);
}
