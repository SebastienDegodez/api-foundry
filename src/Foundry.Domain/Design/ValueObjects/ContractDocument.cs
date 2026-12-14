using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A contract as a source gives it: the name of its artifact and its text.</summary>
public sealed record ContractDocument(string Name, string Content)
{
    /// <summary>
    /// The contract of an API Microcks imported, read unchanged (E1.1); Microcks holding none for <paramref name="api"/> is
    /// refused with <see cref="ImportedApiNotFoundException"/>.
    /// </summary>
    public static ContractDocument OfImported(ApiIdentity api, ContractDocument? held) =>
        held ?? throw new ImportedApiNotFoundException(api);

    /// <summary>
    /// The contract a repository branch holds at <paramref name="location"/>, read unchanged (E1.1); a branch holding none
    /// there is refused with <see cref="RepositoryContractNotFoundException"/>. The caller passes none when the team space's
    /// settings do not reach the repository, so the refusal is the same as for an absent file.
    /// </summary>
    public static ContractDocument OfRepository(ContractLocation location, ContractDocument? held) =>
        held ?? throw new RepositoryContractNotFoundException(location);
}
