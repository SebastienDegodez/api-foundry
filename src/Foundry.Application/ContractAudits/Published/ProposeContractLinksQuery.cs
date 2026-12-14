using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Query of the open host service: the minimal patch that adds these links, deduced from traffic, to this contract text
/// (E3.7, E1.15). Nothing is written.
/// </summary>
public sealed record ProposeContractLinksQuery(string Contract, ValueList<ProposedLinkView> Links);
