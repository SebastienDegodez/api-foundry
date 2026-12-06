using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Query of Test design's open host service: the OpenAPI document consolidated from the traffic of one flow of the team
/// space that has no contract (E2.4), the flow named by its <c>service.name</c> as observed.
/// </summary>
public sealed record ConsolidateTrafficContractQuery(TeamSpaceId TeamSpaceId, string Flow);
