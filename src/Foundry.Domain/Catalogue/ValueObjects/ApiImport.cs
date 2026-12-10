using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// Who owns an API, as the API ownership rule tells it from its importer (its teams, common or unknown), and when Microcks
/// imported it: the import dates the owner and the version (FR-102).
/// </summary>
public sealed record ApiImport(ApiOwner Owner, ImportDate Date);
