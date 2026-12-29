using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// A folder of a repository where the team that owns an API writes for it, that of its contract or the one of its guides beside it, on the
/// branch, the tag or the commit Microcks imports that contract from; none named, the default branch. An empty path is the root.
/// </summary>
public sealed record RepositoryFolder(RepositoryName Repository, string Path, string? Revision)
{
    /// <summary>The path of this file of the folder in the repository.</summary>
    public string PathOf(RepositoryFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return Path.Length == 0 ? file.Name : Path + "/" + file.Name;
    }

    /// <summary>This folder, whatever the branch, the tag or the commit.</summary>
    internal KnownFolder OnAnyBranch() => new(Repository, Path);
}
