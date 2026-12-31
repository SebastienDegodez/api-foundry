using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the APIs Microcks holds with their owner, and who may change one (API ownership rule, §11 Isolation).
/// </summary>
public interface IOwnedApis
{
    /// <summary>
    /// Refuses a change to a contract brought by a team space when Microcks holds an API of the name it describes, in whatever version,
    /// and another team owns it (<c>ApiOwnedByAnotherTeam</c>) or no team does (<c>ApiWithoutOwner</c>, A4.2). A Microcks that does not
    /// answer admits the change, but for an API an administrator assigned (A4.1), whose owner is told without it.
    /// </summary>
    ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken);

    /// <summary>Every API imported into Microcks, with its owner, its import date and its bound repositories.</summary>
    ValueTask<IReadOnlyList<OwnedApi>> ImportedAsync(CancellationToken cancellationToken);

    /// <summary>Every API the catalogue lists (REST, Events and GraphQL), owned by the same rule, each with its protocol (FR-101).</summary>
    ValueTask<IReadOnlyList<OwnedApi>> ServedAsync(CancellationToken cancellationToken);

    /// <summary>The owner of this imported API, of REST or of events; refused when Microcks no longer holds it.</summary>
    ValueTask<ApiOwner> OfImportedAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The owner of a repository.</summary>
    ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken);
}
