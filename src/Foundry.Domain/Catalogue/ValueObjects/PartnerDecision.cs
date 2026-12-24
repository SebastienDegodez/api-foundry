using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// One entry of the journal of the openings to partner companies (FR-601, Q1): the API, the company, whether it was opened,
/// closed or left closed, who decided it and when. Appended, never rewritten: « Inès · 2026-12-10 · Lumen Bank · ouverture ».
/// </summary>
public sealed record PartnerDecision(PartnerMove Move, PartnerDecisionTrace Trace)
{
    /// <summary>The API decided.</summary>
    public ApiName Api => Move.Opening.Api;

    /// <summary>The company it was opened or closed to.</summary>
    public PartnerCompanyId Company => Move.Opening.Company;

    /// <summary>Whether it opened the API to the company.</summary>
    public bool Opens => Move.Opens;

    /// <summary>Whether this decision is about this API and this company.</summary>
    public bool Concerns(PartnerOpening opening) => Move.Opening == opening;
}
