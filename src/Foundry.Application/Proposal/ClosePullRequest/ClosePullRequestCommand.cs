using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command: a person takes back a pull request their team space opened through Foundry, by closing it on its forge, where such
/// pull requests are asked for.
/// </summary>
public sealed record ClosePullRequestCommand(TeamSpaceId TeamSpaceId, PullRequestKind Kind, PullRequestId PullRequest);
