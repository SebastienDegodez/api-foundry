namespace Foundry.Domain.Catalogue;

/// <summary>
/// What the pass of the catalogue found of an API (FR-102, NFR-03, EP-001-S03, EP-001-S10): the state of the audit of its
/// contract and its contract / traffic divergences.
/// </summary>
public sealed record ApiFindings(CatalogueAudit Audit, TrafficDivergences Divergences)
{
    /// <summary>Nothing found yet: never audited, no traffic observed.</summary>
    public static ApiFindings None { get; } = new(CatalogueAudit.None, TrafficDivergences.NotObserved);
}
