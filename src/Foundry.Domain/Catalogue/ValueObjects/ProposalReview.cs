namespace Foundry.Domain.Catalogue;

/// <summary>
/// The review of a proposed contract as any internal team may read it (EP-001-S15, FR-107, NFR-02, NFR-03): its state and
/// its dates; never the reason of a decision nor who decided.
/// </summary>
public sealed record ProposalReview(ProposalReviewState State, ReviewDates Dates)
{
    /// <summary>
    /// Whether the proposed contract still stands as « contrat proposé » (Q1): in review, or accepted and not published yet;
    /// a rejected one no longer does.
    /// </summary>
    public bool IsUnderWay() => State != ProposalReviewState.Rejected;

    internal DateTimeOffset ProposedAt() => Dates.ProposedAt;
}
