using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Query of the open host service: the Arazzo workflow of each Gherkin scenario of these feature documents on this contract
/// (E3.1 to E3.4). The feature documents are only read.
/// </summary>
public sealed record ComposeScenarioWorkflowsQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, ValueList<FeatureDocument> Features);
