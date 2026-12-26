using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>The branch a forge runs a repository by (EP-007): the name the repository has now, which another one led to if it was renamed, and that of its default branch.</summary>
public sealed record DefaultBranch(RepositoryName Repository, string Name);
