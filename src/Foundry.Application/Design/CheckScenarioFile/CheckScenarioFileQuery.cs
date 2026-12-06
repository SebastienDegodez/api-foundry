using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: what one attached feature file gives against the chosen contract, before it is sent with a generation (E1.3,
/// PRD §19 Générer zone 5).
/// </summary>
public sealed record CheckScenarioFileQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, FeatureDocument Feature);
