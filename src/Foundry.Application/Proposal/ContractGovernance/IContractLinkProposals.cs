using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of Proposal (E3.7, E1.15): the minimal patch that adds the links deduced from traffic to the uploaded contract, read
/// from Contract governance. The async twin is the one an async use case awaits; the synchronous member stays for the
/// callers that are synchronous. Its adapter, <c>GovernedContractLinks</c> in
/// Infrastructure, calls the published query of Contract governance and translates its answer.
/// </summary>
public interface IContractLinkProposals
{
    ProposedContractLinks Propose(string contract, ValueList<ProposedContractLink> links);

    /// <summary>The async twin of <see cref="Propose"/>: the same patch.</summary>
    ValueTask<ProposedContractLinks> ProposeAsync(string contract, ValueList<ProposedContractLink> links, CancellationToken cancellationToken);
}
