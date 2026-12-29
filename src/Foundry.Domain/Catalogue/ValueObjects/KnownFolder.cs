using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A folder of a repository where the contract of an API was last imported from, or that goes with it, on any branch. An empty path is the root.</summary>
public sealed record KnownFolder(RepositoryName Repository, string Path)
{
    /// <summary>Whether this folder is the other one, however its repository is written.</summary>
    internal bool IsThatOf(KnownFolder other) => Repository.IsThatOf(other.Repository) && Path == other.Path;
}
