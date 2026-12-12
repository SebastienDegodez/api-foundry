using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The proposed contract of an API without contract, as the catalogue shows it to any internal team (EP-001-S15, FR-107,
/// NFR-02, NFR-03): the state of its review and its date, the date of the proposal while in review, of the decision
/// otherwise. Never the reason of a decision nor who decided.
/// </summary>
public sealed record CatalogueProposalViewModel(ProposalReviewState State, DateTimeOffset At)
{
    /// <summary>The dated review of this proposed contract; none for an API with a contract.</summary>
    public static CatalogueProposalViewModel? Of(ContractProposal? proposal) =>
        proposal is null ? null : new(proposal.Review.State, proposal.Review.Dates.Shown());
}
