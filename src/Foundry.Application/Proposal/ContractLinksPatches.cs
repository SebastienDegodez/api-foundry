using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The links added to a contract from the links deduced and what Contract governance proposed (E3.7).</summary>
internal static class ContractLinksPatches
{
    /// <summary>The links of the deduced ones that can be written, as Contract governance is asked about them.</summary>
    internal static ValueList<ProposedContractLink> Proposable(ValueList<ScenarioWorkflows.DeducedLinkView> deduced) =>
        deduced.Where(link => link.TargetId.Length != 0).Select(Proposed).ToValueList();

    /// <summary>The links added to the contract; none when no link is deduced, and then the proposal is not asked for.</summary>
    internal static ContractLinksPatch Of(ContractDocument contract, ValueList<ScenarioWorkflows.DeducedLinkView> deduced, ProposedContractLinks? proposal)
    {
        if (deduced.Count == 0 || proposal is null)
        {
            return new ContractLinksPatch(ContractLinksPreview.None(), contract.Content);
        }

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
                added.Count == 0 ? string.Empty : ContentDigest.Of(revised).Value),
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
