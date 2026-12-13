namespace Foundry.Domain.Catalogue;

/// <summary>
/// What the pass of the catalogue found of an API (FR-102, NFR-03, EP-001-S03, EP-001-S10, EP-001-S15): where its contract
/// stands and its contract / traffic divergences.
/// </summary>
public sealed record ApiFindings(ContractStanding Contract, TrafficDivergences Divergences)
{
    /// <summary>A contract standing so, no traffic observed.</summary>
    public static ApiFindings Of(ContractStanding contract) => new(contract, TrafficDivergences.NotObserved);

    /// <summary>The same findings with this state of the audit.</summary>
    internal ApiFindings AuditedAs(CatalogueAudit audit) => this with { Contract = Contract with { Audit = audit } };

    /// <summary>The same findings with these contract / traffic divergences.</summary>
    internal ApiFindings ObservedAs(TrafficDivergences divergences) => this with { Divergences = divergences };
}
