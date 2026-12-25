using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// When Microcks imported an API, and from which repositories: the first bound to a team its importer reads, which carries its
/// contract (EP-001-S23, FR-102), and all of them, which tell its owner again (A2.8).
/// </summary>
public sealed record ImportOrigin(ImportDate Date, ImportRepositories Repositories)
{
    /// <summary>An origin whose bound repository alone is known; none for an API whose importer reads no bound repository.</summary>
    public ImportOrigin(ImportDate date, RepositoryName? repository)
        : this(date, new ImportRepositories(repository, null))
    {
    }

    /// <summary>The bound repository that carries the contract.</summary>
    public RepositoryName? Repository => Repositories.Bound;

    /// <summary>Every repository of its importers; none when they are not known.</summary>
    public ImportingRepositories? Importers => Repositories.Importers;
}
