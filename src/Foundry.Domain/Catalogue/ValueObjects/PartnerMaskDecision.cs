using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// One entry of the journal of the masks (FR-602), traced as an opening is: what was masked or lifted, who decided it and
/// when. Appended, never rewritten: « Inès · masque methods.delete · 2026-12-14 10:05 ».
/// </summary>
public sealed record PartnerMaskDecision(PartnerMaskMove Move, PartnerDecisionTrace Trace)
{
    /// <summary>The API decided.</summary>
    public ApiName Api => Move.Subject.Api;

    /// <summary>What was masked or lifted.</summary>
    public PartnerMask Mask => Move.Subject.Mask;

    /// <summary>Whether it masked it.</summary>
    public bool Masks => Move.Kind == PartnerMaskKind.Masking;
}

/// <summary>What the owner team decides: to mask a part of an API from the partners, or to lift its mask.</summary>
public sealed record PartnerMaskMove(ApiMask Subject, PartnerMaskKind Kind);

/// <summary>A mask and the API it is about.</summary>
public sealed record ApiMask(ApiName Api, PartnerMask Mask);
