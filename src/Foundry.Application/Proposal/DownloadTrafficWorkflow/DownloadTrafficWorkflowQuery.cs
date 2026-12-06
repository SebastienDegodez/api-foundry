using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the Arazzo file of one workflow built from traffic, by its id, as the person previewed it (<c>Previewed</c>: the
/// digest of its document) (E3.3, E1.10).
/// </summary>
public sealed record DownloadTrafficWorkflowQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, CorrelationView Correlation, string WorkflowId, string Previewed);
