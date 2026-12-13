namespace Foundry.Domain.Catalogue;

/// <summary>
/// The state of the review of a proposed contract, as the catalogue shows it (EP-001-S15, E1.13): in review, accepted
/// (nothing publishes an accepted proposed contract yet) or rejected.
/// </summary>
public enum ProposalReviewState
{
    InReview,
    Accepted,
    Rejected,
}
