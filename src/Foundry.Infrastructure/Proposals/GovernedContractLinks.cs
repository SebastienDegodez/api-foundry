using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The anti-corruption layer of Proposal's <see cref="IContractLinkProposals"/>: asks Contract governance's published
/// <see cref="IContractLinks"/> and translates the records field by field, in the same order. Decides nothing.
/// </summary>
internal sealed class GovernedContractLinks(IContractLinks published) : IContractLinkProposals
{
    public async ValueTask<ProposedContractLinks> ProposeAsync(string contract, ValueList<ProposedContractLink> links, CancellationToken cancellationToken)
    {
        var answer = await published.ProposeAsync(new ProposeContractLinksQuery(contract, links.Select(Proposed).ToValueList()), cancellationToken);
        return new ProposedContractLinks(answer.Revised, answer.Refused.Select(Refused).ToValueList());
    }

    private static ProposedLinkView Proposed(ProposedContractLink link) => new(
        link.Operation,
        link.Status,
        link.Name,
        link.TargetId,
        link.Parameters.Select(parameter => new ProposedLinkView.ParameterView(parameter.Name, parameter.Expression)).ToValueList(),
        link.Calls);

    private static ProposedContractLink Refused(ProposedLinkView link) => new(
        link.Operation,
        link.Status,
        link.Name,
        link.TargetId,
        link.Parameters.Select(parameter => new ProposedContractLink.Parameter(parameter.Name, parameter.Expression)).ToValueList(),
        link.Calls);
}
