using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Query of the open host service: the Arazzo workflows of the journeys the team space's traffic correlates, on this
/// contract (E3.1, E3.2, E3.4, §14 H9).
/// </summary>
public sealed record ComposeTrafficWorkflowsQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract, CorrelationView Correlation);
