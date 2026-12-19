using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ChangesPageGuides;

/// <summary>
/// The rules of the guide under a breaking change of the « Changements » page beyond its scenarios (FR-304, NFR-03): only
/// the review that accepted a guide publishes it, never one that rejected it; and a review is « ancien » strictly beyond
/// the staleness threshold of the instance, never at it exactly.
/// </summary>
public sealed class PublishedGuidesTest
{
    private static readonly MigrationGuideId Status = new("3f9c2a71b04e8d15");
    private static readonly MigrationGuideId CustomerId = new("a1b2c3d4e5f60718");
    private static readonly GuideReviewer OrdersTeam = new(new TeamSpaceId("orders-team"), new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero));
    private static readonly StalenessThreshold SevenDays = new(TimeSpan.FromDays(7));

    [Fact]
    public void The_review_that_accepted_a_guide_publishes_it()
    {
        var accepted = new MigrationGuideReview(Status, new GuideVerdict(OrdersTeam, new PublishedGuide(new GuideExplanation("status sans PENDING"), null)));

        Assert.Same(accepted, MigrationGuideReviews.Of([accepted]).PublishedOf(Status));
    }

    [Fact]
    public void A_guide_rejected_or_never_reviewed_is_not_published()
    {
        var reviews = MigrationGuideReviews.Of([new MigrationGuideReview(CustomerId, new GuideVerdict(OrdersTeam, null))]);

        Assert.Null(reviews.PublishedOf(CustomerId));
        Assert.Null(reviews.PublishedOf(Status));
    }

    [Theory]
    [InlineData(7 * 24 * 60, false)]
    [InlineData(7 * 24 * 60 + 1, true)]
    [InlineData(0, false)]
    public void A_review_is_old_strictly_beyond_the_threshold_of_the_instance(int minutesLater, bool stale) =>
        Assert.Equal(stale, OrdersTeam.IsStaleUnder(SevenDays, OrdersTeam.At.AddMinutes(minutesLater)));

    [Fact]
    public void A_guide_published_without_verified_example_shows_its_explanation_and_review_without_calls()
    {
        var accepted = new MigrationGuideReview(Status, new GuideVerdict(OrdersTeam, new PublishedGuide(new GuideExplanation("status sans PENDING"), null)));

        var guide = ChangeGuideViewModel.Of(accepted, SevenDays, OrdersTeam.At.AddDays(1));

        Assert.Equal((true, "status sans PENDING", null, "orders-team", false), (guide.Published, guide.Explanation, guide.Calls, guide.ReviewedBy, guide.Stale));
    }
}
