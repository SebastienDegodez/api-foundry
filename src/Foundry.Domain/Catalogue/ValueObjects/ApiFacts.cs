using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The dated facts the catalogue keeps of an API (FR-102, NFR-03): its import, which gives its owner and its date, and
/// what the pass found of it, the state of the audit of its contract and its contract / traffic divergences.
/// </summary>
public sealed record ApiFacts(ApiImport Import, ApiFindings Findings)
{
    public CatalogueAudit Audit => Findings.Audit;

    public TrafficDivergences Divergences => Findings.Divergences;

    /// <summary>The same facts with this state of the audit.</summary>
    internal ApiFacts AuditedAs(CatalogueAudit audit) => this with { Findings = Findings with { Audit = audit } };

    /// <summary>The same facts with these divergences.</summary>
    internal ApiFacts ObservedAs(TrafficDivergences divergences) => this with { Findings = Findings with { Divergences = divergences } };

    internal ImportDate Imported() => Import.Date;

    internal ApiOwner Owner() => Import.Owner;
}
