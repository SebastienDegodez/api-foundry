using Foundry.Application.Design.Published;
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
    /// <summary>
    /// The contract of the source that holds it, read through the given function only for the source named: Microcks answers
    /// through <paramref name="imported"/>, the team's repository through <paramref name="repository"/> (one read). None when
    /// the source holds none, or names no known source.
    /// </summary>
    public static async ValueTask<LocatedContract?> OfAsync(
        string source, string artifact, Func<ValueTask<ContractText?>> imported, Func<ValueTask<RepositoryContract?>> repository) => source switch
        {
            PublishedContractSources.Microcks => await ImportedAsync(imported, artifact),
            PublishedContractSources.Git => InRepository(await repository()),
            _ => null,
        };

    private static async ValueTask<LocatedContract?> ImportedAsync(Func<ValueTask<ContractText?>> text, string artifact)
    {
        try
        {
            return await text() is { } found && found.Artifact == artifact ? new LocatedContract(found.Content, null) : null;
        }
        catch (ImportedContractNotSupportedException)
        // Stryker disable once Block : an emptied catch ends the method on the default return Stryker adds, null, as this one does
        {
            return null;
        }
    }

    private static LocatedContract? InRepository(RepositoryContract? found) =>
        found is { } contract ? new LocatedContract(contract.Content, new RepositoryBranch(contract.Repository, new BranchName(PublishedContractSources.MainBranch))) : null;
}
