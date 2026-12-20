using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// When Microcks imported an API, and the repository bound to a team that carries its contract, the first its importer
/// reads (EP-001-S23, FR-102); none for an API whose importer reads no bound repository.
/// </summary>
public sealed record ImportOrigin(ImportDate Date, RepositoryName? Repository);
