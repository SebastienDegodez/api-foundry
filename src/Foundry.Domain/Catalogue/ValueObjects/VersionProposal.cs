using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a notice to the consumers is about (FR-303, Q4): an API and the pull request that proposes a new version of it, as
/// the comparisons are keyed; a new proposal of the same pull request is the same proposal.
/// </summary>
public sealed record VersionProposal(ApiName Api, PullRequestKey PullRequest);
