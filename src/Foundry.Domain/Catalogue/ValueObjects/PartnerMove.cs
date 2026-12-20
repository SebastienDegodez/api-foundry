namespace Foundry.Domain.Catalogue;

/// <summary>What the owner team decides for an API and a partner company (FR-601): to open it, or to close it again.</summary>
public sealed record PartnerMove(PartnerOpening Opening, PartnerDecisionKind Kind)
{
    /// <summary>Whether this move opens the API to the company.</summary>
    public bool Opens => Kind == PartnerDecisionKind.Opening;
}
