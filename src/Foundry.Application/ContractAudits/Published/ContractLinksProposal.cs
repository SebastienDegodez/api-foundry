using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published read model: the contract text with the links added, every other line as written, and the links that could not
/// be added (E3.7, E1.15). Evolution rule: additions only.
/// </summary>
public sealed record ContractLinksProposal(string Revised, ValueList<ProposedLinkView> Refused);
