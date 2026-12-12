using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The dated facts the catalogue keeps of an API (FR-102, NFR-03): its import, which gives its owner and its date, and where
/// its contract stands: the state of its audit and, for an API without contract, its proposed contract (EP-001-S15).
/// </summary>
public sealed record ApiFacts(ApiImport Import, ContractStanding Contract)
{
    /// <summary>The facts of an API with a contract, in this state of its audit.</summary>
    public ApiFacts(ApiImport import, CatalogueAudit audit)
        : this(import, ContractStanding.Audited(audit))
    {
    }

    public CatalogueAudit Audit => Contract.Audit;

    public ContractProposal? Proposal => Contract.Proposal;

    internal ImportDate Imported() => Import.Date;

    internal ApiOwner Owner() => Import.Owner;
}
