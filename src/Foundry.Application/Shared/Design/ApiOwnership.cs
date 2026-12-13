using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// The API ownership rule (§11 Isolation): an imported API belongs to the teams its importer's repository is bound to;
/// an API of no bound repository is common; an owner that cannot be told admits no team.
/// </summary>
public sealed class ApiOwnership(IMicrocksContractsGateway microcks, IRepositoryOwners owners)
{
    /// <summary>Every API imported into Microcks, with its owner, its import date and its bound repositories.</summary>
    public IReadOnlyList<OwnedApi> Imported() => [.. microcks.ImportedApis().Select(Owned)];

    /// <summary>Every API the catalogue lists (REST, Events and GraphQL), owned by the same rule, each with its protocol (FR-101).</summary>
    public IReadOnlyList<OwnedApi> Served() => [.. microcks.ServedApis().Select(Owned)];

    /// <summary>The owner of this imported API; refused when Microcks no longer holds it.</summary>
    public ApiOwner OfImported(ApiIdentity api) =>
        Imported().FirstOrDefault(owned => owned.Api == api)?.Owner ?? throw new ImportedApiNotFoundException(api);

    public ApiOwner OfRepository(RepositoryName repository) => owners.OwnerOf(repository);

    private OwnedApi Owned(ImportedApi imported)
    {
        var owner = ApiOwner.OfImporter(TeamsOf(imported.Repositories), TeamsOf(imported.UnlinkedRepositories));
        return new OwnedApi(imported.Api, owner, imported.Labels)
        {
            ImportedAt = imported.ImportedAt,
            Protocol = imported.Protocol,
            BoundRepositories = [.. imported.Repositories.Where(repository => OfRepository(repository).Teams.Count > 0)],
        };
    }

    private List<TeamSpaceId> TeamsOf(IEnumerable<RepositoryName> repositories) =>
        [.. repositories.Distinct().SelectMany(repository => OfRepository(repository).Teams)];
}
