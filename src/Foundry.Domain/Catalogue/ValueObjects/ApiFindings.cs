namespace Foundry.Domain.Catalogue;

/// <summary>
/// What the pass of the catalogue found of an API (FR-102, FR-104, NFR-03, EP-001-S03, EP-001-S07, EP-001-S10, EP-001-S15):
/// where its contract stands, and the evidence of its use, its contract / traffic divergences and its delivered examples.
/// </summary>
public sealed record ApiFindings(ContractStanding Contract, ApiEvidence Evidence)
{
    /// <summary>A contract standing so, with these divergences and no example delivered.</summary>
    public ApiFindings(ContractStanding contract, TrafficDivergences divergences)
        : this(contract, new ApiEvidence(divergences, ApiExamples.None))
    {
    }

    /// <summary>Its contract / traffic divergences.</summary>
    public TrafficDivergences Divergences => Evidence.Divergences;

    /// <summary>Its examples a merged pull request delivered.</summary>
    public ApiExamples Examples => Evidence.Examples;

    /// <summary>A contract standing so, no traffic observed.</summary>
    public static ApiFindings Of(ContractStanding contract) => new(contract, TrafficDivergences.NotObserved);

    /// <summary>The same findings with this state of the audit.</summary>
    internal ApiFindings AuditedAs(CatalogueAudit audit) => this with { Contract = Contract with { Audit = audit } };

    /// <summary>The same findings with these contract / traffic divergences.</summary>
    internal ApiFindings ObservedAs(TrafficDivergences divergences) => this with { Evidence = Evidence with { Divergences = divergences } };

    /// <summary>The same findings with these delivered examples.</summary>
    internal ApiFindings ExaminedAs(ApiExamples examples) => this with { Evidence = Evidence with { Examples = examples } };
}
