using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command: ask the forge, in every team space, how each pull request of the delivered examples journal still opened
/// stands, and keep the ones merged or closed without a merge (FR-104).
/// </summary>
public sealed record FollowOpenedPullRequestsCommand(PassId PassId);
