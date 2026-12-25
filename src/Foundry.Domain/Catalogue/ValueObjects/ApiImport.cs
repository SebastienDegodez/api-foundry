using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// Who owns an API, as the API ownership rule tells it from its importer (its teams, common or unknown), and when and from
/// where Microcks imported it: the import dates the owner and the version (FR-102), and names the repository bound to a
/// team that carries its contract (EP-001-S23).
/// </summary>
public sealed record ApiImport(ApiOwner Owner, ImportOrigin Origin)
{
    /// <summary>An import whose importer reads no repository bound to a team.</summary>
    public ApiImport(ApiOwner owner, ImportDate date)
        : this(owner, new ImportOrigin(date, new ImportRepositories(null, null)))
    {
    }

    /// <summary>The same import, owned by the teams its repositories belong to now; the same owner when its importers are not known.</summary>
    internal ApiImport OwnedAs(Func<RepositoryName, ApiOwner> ownerOf) => Origin.Importers is { } importers
        ? new ApiImport(importers.OwnedBy(ownerOf), Origin with { Repositories = new ImportRepositories(importers.BoundBy(ownerOf), importers) })
        : this;

    /// <summary>When Microcks imported it; no date when it gives none.</summary>
    public ImportDate Date => Origin.Date;

    /// <summary>The bound repository that carries its contract; none when its importer reads no bound repository.</summary>
    public RepositoryName? Repository => Origin.Repository;
}
