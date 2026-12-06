using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the Arazzo file of one workflow, by its id (two scenarios may share a reference, never an id), as the person
/// previewed it (<c>Previewed</c>: the digest of its document) (E3.3, E1.10).
/// </summary>
public sealed record DownloadScenarioWorkflowQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, ValueList<FeatureDocument> Features, string WorkflowId, string Previewed);
