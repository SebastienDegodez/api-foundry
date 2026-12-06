using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Query of the open host service: the transitions of the lifecycles of this contract covered on those possible, for this
/// team space (E3.5).
/// </summary>
public sealed record ReportTransitionCoverageQuery(TeamSpaceId TeamSpaceId, ContractDocument Contract);
