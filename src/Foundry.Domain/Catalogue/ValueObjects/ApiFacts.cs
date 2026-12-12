using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The dated facts the catalogue keeps of an API (FR-102, NFR-03): its import, which gives its owner and its date, and the
/// state of the audit of its contract.
/// </summary>
public sealed record ApiFacts(ApiImport Import, CatalogueAudit Audit)
{
    internal ImportDate Imported() => Import.Date;

    internal ApiOwner Owner() => Import.Owner;
}
