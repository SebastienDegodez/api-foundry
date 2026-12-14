namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (E3.7, E1.15): the minimal patch that adds the links deduced from traffic
/// to one contract text, as plain records. Synchronous while the Proposal use cases that call it are. Implemented by
/// <c>ContractLinkAnswers</c>.
/// </summary>
public interface IContractLinks
{
    ValueTask<ContractLinksProposal> ProposeAsync(ProposeContractLinksQuery query, CancellationToken cancellationToken);
}
