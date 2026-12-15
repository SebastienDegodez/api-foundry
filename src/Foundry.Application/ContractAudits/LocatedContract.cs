using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// One contract of a team space as its source holds it now (E1.9, E2.4): its text and, when it was read in the team's
/// repository, the branch it was read on. <see cref="OfAsync"/> decides which source answers the contract of an audit or a
/// departure: a Microcks contract is the one of its artifact name; a repository contract is the one of its path on the
/// main branch, read once. A source that holds none of it answers none. Reads only.
/// </summary>
public sealed record LocatedContract(string Content, RepositoryBranch? Branch)
{
    /// <summary>The branch a repository contract is read on.</summary>
    private const string MainBranch = "main";

    /// <summary>The source of a contract Microcks holds.</summary>
    private const string MicrocksSource = "microcks";

    /// <summary>The source of a contract the team's repository holds.</summary>
    private const string GitSource = "git";

    /// <summary>
    /// The contract of the source that holds it, read through the given function only for the source named: Microcks answers
    /// through <paramref name="imported"/>, the team's repository through <paramref name="repository"/> (one read). None when
    /// the source holds none, or names no known source.
    /// </summary>
    public static async ValueTask<LocatedContract?> OfAsync(
        string source, string artifact, Func<ValueTask<ContractText?>> imported, Func<ValueTask<RepositoryContract?>> repository) => source switch
        {
            MicrocksSource => await ImportedAsync(imported, artifact),
            GitSource => InRepository(await repository()),
            _ => null,
        };

    private static async ValueTask<LocatedContract?> ImportedAsync(Func<ValueTask<ContractText?>> text, string artifact)
    {
        try
        {
            return await text() is { } found && found.Artifact == artifact ? new LocatedContract(found.Content, null) : null;
        }
        catch (ImportedContractNotSupportedException)
        {
            return null;
        }
    }

    private static LocatedContract? InRepository(RepositoryContract? found) =>
        found is { } contract ? new LocatedContract(contract.Content, new RepositoryBranch(contract.Repository, new BranchName(MainBranch))) : null;
}
