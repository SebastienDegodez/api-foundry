using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Where a contract is written: a path on a branch of a repository (E1.1).</summary>
public sealed record ContractLocation(RepositoryBranch Branch, ContractPath Path)
{
    public static ContractLocation Of(Forge forge, string repository, string branch, string path) =>
        new(RepositoryBranch.Of(forge, repository, branch), new ContractPath(path));
}
