using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>A pull request a team space opened: where it comes from, and where it lives.</summary>
public sealed record TeamPullRequest(PullRequestOrigin Origin, PullRequestLocation Location);
