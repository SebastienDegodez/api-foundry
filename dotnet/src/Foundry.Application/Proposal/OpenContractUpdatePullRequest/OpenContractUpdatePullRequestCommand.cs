using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command: open the pull request that updates an API's contract to its traffic, the one previewed, by its digest (E2.10,
/// E2.13, principle 1).
/// </summary>
public sealed record OpenContractUpdatePullRequestCommand(TeamSpaceId TeamSpaceId, ApiIdentity Api, string Previewed, Reviewer Author);
