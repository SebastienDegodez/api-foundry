using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The folder where the team that owns an API writes its guides: <c>guides</c>, beside its contract, on the branch, the tag or the
/// commit Microcks imports that contract from; none named, the default branch.
/// </summary>
public sealed record GuideFolder(RepositoryName Repository, string Path, string? Revision)
{
    /// <summary>Whether this folder is the other one, on any branch.</summary>
    internal bool IsThatOf(GuideFolder? other) => other is not null && Repository.IsThatOf(other.Repository) && Path == other.Path;
}
