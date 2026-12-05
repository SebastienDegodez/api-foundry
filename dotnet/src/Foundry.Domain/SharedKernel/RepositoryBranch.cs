namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A branch of a git repository (E1.1, E1.5). Shared kernel: Test design reads a contract on one, Proposal and
/// decision opens a pull request onto one.
/// </summary>
public sealed record RepositoryBranch(RepositoryName Repository, BranchName Branch)
{
    public static RepositoryBranch Of(Forge forge, string repository, string branch) =>
        new(new RepositoryName(forge, repository), new BranchName(branch));
}
