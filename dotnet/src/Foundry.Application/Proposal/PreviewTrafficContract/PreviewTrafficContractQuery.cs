using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Query: the OpenAPI document consolidated from the traffic of one flow, and the checks of E1.10 on it, before anything
/// leaves (E2.4).
/// </summary>
public sealed record PreviewTrafficContractQuery(TeamSpaceId TeamSpaceId, string Flow);
