using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The owner team that reviewed a migration guide, and when (FR-304): « relu par payments-team le 2026-12-10 ».</summary>
public sealed record GuideReviewer(TeamSpaceId Team, DateTimeOffset At)
{
    /// <summary>
    /// Whether the review, seen at <paramref name="now"/>, is older than the staleness threshold of the instance, strictly:
    /// the guide is then « ancien », as any page of the portal past its threshold (NFR-03).
    /// </summary>
    public bool IsStaleUnder(StalenessThreshold threshold, DateTimeOffset now) => CatalogueVerification.Of(At, now).IsStaleUnder(threshold);
}
