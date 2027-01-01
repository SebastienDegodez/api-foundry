using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>A pull request a team space opened: the API whose proposal it delivers, none when it delivers none, and where it lives.</summary>
public sealed record TeamPullRequest(ApiName? Api, PullRequestLocation Location);
