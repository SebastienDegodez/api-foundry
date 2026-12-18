namespace Foundry.Domain.Catalogue;

/// <summary>
/// The review of a migration guide by the owner team (FR-304): which guide, and the verdict; final once recorded.
/// </summary>
public sealed record MigrationGuideReview(MigrationGuideId Guide, GuideVerdict Verdict)
{
    /// <summary>Whether the owner team accepted it: then it is published.</summary>
    public bool IsAccepted() => Verdict.IsAccepted();

    /// <summary>The guide published as it was accepted; none once rejected.</summary>
    public PublishedGuide? Published() => Verdict.Published;

    /// <summary>Who reviewed it and when.</summary>
    public GuideReviewer Reviewer() => Verdict.Reviewer;
}
