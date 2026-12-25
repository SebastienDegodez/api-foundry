using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>The reviews of the migration guides of an API, first-class collection, in the order they were recorded (FR-304).</summary>
public sealed class MigrationGuideReviews : IEnumerable<MigrationGuideReview>
{
    private readonly IReadOnlyList<MigrationGuideReview> reviews;

    private MigrationGuideReviews(IEnumerable<MigrationGuideReview> reviews)
    {
        this.reviews = [.. reviews];
    }

    /// <summary>No guide reviewed.</summary>
    public static MigrationGuideReviews None { get; } = new([]);

    /// <summary>These reviews, in their order.</summary>
    public static MigrationGuideReviews Of(IEnumerable<MigrationGuideReview> reviews) => new(reviews);

    /// <summary>The review of this guide; none while no one reviewed it.</summary>
    public MigrationGuideReview? Of(MigrationGuideId guide) => reviews.FirstOrDefault(review => review.Guide == guide);

    /// <summary>The review that published this guide; none while it is in review or once it was rejected (FR-304).</summary>
    public MigrationGuideReview? PublishedOf(MigrationGuideId guide) => Of(guide) is { } review && review.IsAccepted() ? review : null;

    /// <summary>The breaking changes of this comparison whose guide is published, in the order of its changes (FR-609), its version in force served as these announcements say.</summary>
    public PublishedVersion PublishedFor(VersionComparison comparison, ServiceEndAnnouncements ends) => new(new ComparedRelease(comparison, ends.Until(comparison.Versions().Current)),
    [
        .. comparison.BreakingChanges()
            .Select(change => PublishedOf(MigrationGuideId.Of(comparison, change)) is { } review ? new PublishedChange(change, review) : null)
            .OfType<PublishedChange>(),
    ]);

    public IEnumerator<MigrationGuideReview> GetEnumerator() => reviews.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
