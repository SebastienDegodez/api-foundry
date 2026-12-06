using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: the coverage of each contract this team space owns or shares by its traffic, in both directions (E2.18); of one
/// API only when it names one, so that the update of a contract never misses it past the contracts one answer measures.
/// </summary>
public sealed record MeasureContractCoverageQuery(TeamSpaceId TeamSpaceId, ApiIdentity? Only = null);
