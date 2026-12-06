using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: how the team's Gherkin scenarios link to the operations of a contract, which mapping references are orphans and
/// which scenarios are not covered (E1.3).
/// </summary>
public sealed record TraceScenariosQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, ValueList<FeatureDocument> Features);
