namespace Foundry.Application.Catalogue;

/// <summary>
/// The proposed contract of an API without contract, as the catalogue shows it to any internal team (EP-001-S15, FR-107,
/// NFR-02, NFR-03): the state of its review and its date, the date of the proposal while in review, of the decision
/// otherwise. Never the reason of a decision nor who decided.
/// </summary>
public sealed record CatalogueProposalViewModel(ProposalReviewState State, DateTimeOffset At);

/// <summary>The state of the review of a proposed contract: in review, accepted (nothing publishes it yet) or rejected.</summary>
public enum ProposalReviewState
{
    InReview,
    Accepted,
    Rejected,
}
