namespace Foundry.Domain.Catalogue;

/// <summary>A breaking change of a comparison and the review that published its guide (FR-304).</summary>
public sealed record PublishedChange(NamedChange Change, MigrationGuideReview Review)
{
    /// <summary>The day the owner team published the guide (UTC).</summary>
    internal DateOnly PublishedOn() => DateOnly.FromDateTime(Review.Reviewer().At.UtcDateTime);

    /// <summary>What the owner team published.</summary>
    internal PublishedGuide Guide() => Review.Published()!;
}
