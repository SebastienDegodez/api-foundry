namespace Foundry.Domain.Catalogue;

/// <summary>
/// The verdict of the owner team on a migration guide (FR-304): who reviewed it and when, and, once accepted, the guide
/// published as it was accepted; none once rejected, which publishes nothing.
/// </summary>
public sealed record GuideVerdict(GuideReviewer Reviewer, PublishedGuide? Published)
{
    /// <summary>Whether the guide was accepted, and so published.</summary>
    public bool IsAccepted() => Published is not null;
}
