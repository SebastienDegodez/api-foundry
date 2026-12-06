using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the Arazzo workflows of these feature documents on this contract, each built one with its file, digest and the checks of E1.10 (E3.3).</summary>
public sealed record PreviewScenarioWorkflowsQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, ValueList<FeatureDocument> Features);
