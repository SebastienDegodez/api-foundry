using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The dated facts the catalogue keeps of an API (FR-102, NFR-03): its import, which gives its owner and its date, and
/// what the pass found of it: where its contract stands, the state of its audit and, for an API without contract, its
/// proposed contract (EP-001-S15), its contract / traffic divergences (EP-001-S10) and its delivered examples (EP-001-S07).
/// </summary>
public sealed record ApiFacts(ApiImport Import, ApiFindings Findings)
{
    /// <summary>The facts of an API with a contract, in this state of its audit, no traffic observed.</summary>
    public ApiFacts(ApiImport import, CatalogueAudit audit)
        : this(import, ContractStanding.Audited(audit))
    {
    }

    /// <summary>The facts of an API whose contract stands so, no traffic observed.</summary>
    public ApiFacts(ApiImport import, ContractStanding contract)
        : this(import, ApiFindings.Of(contract))
    {
    }

    public ContractStanding Contract => Findings.Contract;

    public CatalogueAudit Audit => Contract.Audit;

    public ContractProposal? Proposal => Contract.Proposal;

    public TrafficDivergences Divergences => Findings.Divergences;

    public ApiExamples Examples => Findings.Examples;

    /// <summary>The same facts with this state of the audit.</summary>
    internal ApiFacts AuditedAs(CatalogueAudit audit) => this with { Findings = Findings.AuditedAs(audit) };

    /// <summary>The same facts with these divergences.</summary>
    internal ApiFacts ObservedAs(TrafficDivergences divergences) => this with { Findings = Findings.ObservedAs(divergences) };

    /// <summary>The same facts with these delivered examples.</summary>
    internal ApiFacts ExaminedAs(ApiExamples examples) => this with { Findings = Findings.ExaminedAs(examples) };

    /// <summary>The same facts, owned by the teams the repositories belong to now (A2.8), unless <paramref name="assigned"/> tells another owner (A4.1).</summary>
    internal ApiFacts OwnedAs(Func<RepositoryName, ApiOwner> ownerOf, Func<ApiOwner, ApiOwner> assigned)
    {
        var import = Import.OwnedAs(ownerOf);
        return this with { Import = import with { Owner = assigned(import.Owner) } };
    }

    /// <summary>The same facts, with the owner <paramref name="told"/> tells from theirs.</summary>
    internal ApiFacts OwnedAs(Func<ApiOwner, ApiOwner> told) => this with { Import = Import with { Owner = told(Import.Owner) } };

    /// <summary>The same facts, their owner unknown; those of an API without contract stay, since no repository tells its owner.</summary>
    internal ApiFacts OwnedByNobodyKnown() => Proposal is null ? this with { Import = Import with { Owner = ApiOwner.Unknown() } } : this;

    internal ImportDate Imported() => Import.Date;

    internal ApiOwner Owner() => Import.Owner;
}
