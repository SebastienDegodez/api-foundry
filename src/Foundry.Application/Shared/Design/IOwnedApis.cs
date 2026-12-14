using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Port: the APIs Microcks holds with their owner, and who may change one (API ownership rule, §11 Isolation). Synchronous
/// while its callers are: the adapter reads Microcks and the repository owners in the same thread.
/// </summary>
public interface IOwnedApis
{
    /// <summary>Every API imported into Microcks, with its owner, its import date and its bound repositories.</summary>
    IReadOnlyList<OwnedApi> Imported();

    /// <summary>The owner of this imported API; refused when Microcks no longer holds it.</summary>
    ApiOwner OfImported(ApiIdentity api);

    ApiOwner OfRepository(RepositoryName repository);

    /// <summary>
    /// Refuses a change to a contract brought by a team space when Microcks holds the API it describes and another team owns
    /// it (<c>ApiOwnedByAnotherTeam</c>). A Microcks that does not answer admits the change: the pull request is checked anyway.
    /// </summary>
    void RequireChangeOf(TeamSpaceId teamSpaceId, ContractDocument contract);

    /// <summary>The async twin of <see cref="RequireChangeOf"/>.</summary>
    ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Imported"/>.</summary>
    ValueTask<IReadOnlyList<OwnedApi>> ImportedAsync(CancellationToken cancellationToken);

    /// <summary>Every API the catalogue lists (REST, Events and GraphQL), owned by the same rule, each with its protocol (FR-101).</summary>
    ValueTask<IReadOnlyList<OwnedApi>> ServedAsync(CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="OfImported"/>.</summary>
    ValueTask<ApiOwner> OfImportedAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="OfRepository"/>.</summary>
    ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken);
}
