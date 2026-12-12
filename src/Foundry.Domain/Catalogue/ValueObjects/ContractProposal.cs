namespace Foundry.Domain.Catalogue;

/// <summary>
/// The proposed contract of an API without contract, as the catalogue keeps it (EP-001-S15, FR-107): the review of the
/// proposal and the shape of the contract; nothing private of the team that received it (NFR-02).
/// </summary>
public sealed record ContractProposal(ProposalReview Review, ProposedShape Shape)
{
    internal DateTimeOffset ProposedAt() => Review.Dates.ProposedAt;

    internal bool IsUnderWay() => Review.IsUnderWay();
}
