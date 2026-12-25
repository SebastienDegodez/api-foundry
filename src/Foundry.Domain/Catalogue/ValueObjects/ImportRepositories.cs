using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The repository bound to a team that carries the contract of an API, none when its importers read no bound one, and every
/// repository of its importers; none known for an API without importer, or read before they were kept.
/// </summary>
public sealed record ImportRepositories(RepositoryName? Bound, ImportingRepositories? Importers);
