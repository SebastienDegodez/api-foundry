using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the Arazzo workflows of the journeys the team space's traffic correlates, on this contract, each built one with
/// its file, digest and the checks of E1.10 (E3.1, E3.3).
/// </summary>
public sealed record PreviewTrafficWorkflowsQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, CorrelationView Correlation);
