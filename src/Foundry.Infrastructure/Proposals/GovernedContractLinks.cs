using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The anti-corruption layer of Proposal's <see cref="IContractLinkProposals"/>: asks Contract governance's published
/// <see cref="IContractLinks"/> and translates the records field by field, in the same order. Decides nothing. The published
/// query is synchronous until Contract governance converts its use cases: its twin answers what the query answers, with no
/// wait on a task.
/// </summary>
internal sealed class GovernedContractLinks(IContractLinks published) : IContractLinkProposals
{
    public ProposedContractLinks Propose(string contract, ValueList<ProposedContractLink> links)
    {
        var answer = published.Propose(new ProposeContractLinksQuery(contract, links.Select(Proposed).ToValueList()));
        return new ProposedContractLinks(answer.Revised, answer.Refused.Select(Refused).ToValueList());
    }

    public ValueTask<ProposedContractLinks> ProposeAsync(string contract, ValueList<ProposedContractLink> links, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Propose(contract, links));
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
