using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of Proposal (E3.7, E1.15): the minimal patch that adds the links deduced from traffic to the uploaded contract, read
/// from Contract governance. Synchronous while the use cases that call it are. Its adapter, <c>GovernedContractLinks</c> in
/// Infrastructure, calls the published query of Contract governance and translates its answer.
/// </summary>
public interface IContractLinkProposals
{
    ProposedContractLinks Propose(string contract, ValueList<ProposedContractLink> links);
}
