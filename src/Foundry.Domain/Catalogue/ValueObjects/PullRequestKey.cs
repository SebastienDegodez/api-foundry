using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Which pull request proposes a version (FR-301): its repository and its number on that repository.</summary>
public sealed record PullRequestKey(RepositoryName Repository, PullRequestNumber Number);
