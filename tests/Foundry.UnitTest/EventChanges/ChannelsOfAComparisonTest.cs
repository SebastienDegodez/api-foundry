using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.MigrationGuides;
using Foundry.UnitTest.PartnerChanges;
using ComparedChange = Foundry.Domain.Catalogue.ComparedChange;

namespace Foundry.UnitTest.EventChanges;

/// <summary>
/// The rules of the catalogue for a comparison of an Events API: a side of a channel stands for an operation, keeps every name its teams
/// may know it by, and what was not compared is kept beside the changes, the first places named and the others counted.
/// </summary>
public sealed class ChannelsOfAComparisonTest
{
    private static readonly OperationKey Sent = new("SEND orders/created");

    [Theory]
    [InlineData("SEND orders/created", "sends", "orders/created")]
    [InlineData("RECEIVE orders cancel", "receives", "orders cancel")]
    [InlineData("CHANNEL orders", "unsaid", "orders")]
    public void The_key_of_a_side_of_a_channel_tells_its_direction_and_its_address(string key, string direction, string address)
    {
        Assert.Equal(new ChannelSide(direction, address), ChannelSide.Of(new OperationKey(key)));
        Assert.Equal(new ChannelSideViewModel(address, direction), ChannelSideViewModel.Of(new OperationKey(key)));
    }

    [Fact]
    public void An_operation_of_a_REST_API_is_no_side_of_a_channel()
    {
        Assert.Null(ChannelSide.Of(new OperationKey("GET /orders")));
        Assert.Null(ChannelSideViewModel.Of(new OperationKey("GET /orders")));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(100, 100, 0)]
    [InlineData(103, 100, 3)]
    public void The_first_hundred_places_not_compared_are_named_and_the_others_counted(int places, int named, int others)
    {
        var uncompared = UncomparedPlaces.Of([.. Enumerable.Repeat(Place, places)]);

        Assert.Equal((named, others, places == 0), (uncompared.Named.Count, uncompared.Others, uncompared.AreNone()));
        Assert.Equal((named, others), (UncomparedPlacesViewModel.Of(uncompared).Places.Count, UncomparedPlacesViewModel.Of(uncompared).Others));
    }

    [Fact]
    public void A_comparison_is_silent_only_when_nothing_changes_and_everything_was_compared()
    {
        var one = ChangedOperations.Of([new ChangedOperation(new OperationName(Sent, null), new OperationChanges([Removed("property")]))]);

        Assert.True(ChangedOperations.Of([]).AreSilent());
        Assert.False(one.AreSilent());
        Assert.False(ChangedOperations.Of([]).Beside(UncomparedPlaces.Of([Place])).AreSilent());
        Assert.False(ChangedOperations.Unclassified.AreSilent());
    }

    [Fact]
    public void What_was_not_compared_is_told_beside_the_changes_and_never_of_two_texts_not_compared_at_all()
    {
        var one = ChangedOperations.Of([new ChangedOperation(new OperationName(Sent, null), new OperationChanges([Removed("property")]))]);

        var beside = one.Beside(UncomparedPlaces.Of([Place]));

        Assert.Equal([Place], beside.NotCompared.Named);
        Assert.False(beside.Unavailable);
        Assert.Single(beside);
        var unavailable = ChangedOperations.Unclassified.Beside(UncomparedPlaces.Of([Place]));
        Assert.True(unavailable.Unavailable);
        Assert.True(unavailable.NotCompared.AreNone());
    }

    [Fact]
    public void A_side_of_a_channel_keeps_every_name_and_an_operation_the_first_alone()
    {
        var channel = Named(Sent, "SUBSCRIBE orders/created", "SEND onOrder", "SUBSCRIBE orders/created");
        var operation = Named(new OperationKey("GET /orders"), "orders.list", "orders.all");

        Assert.Equal(("SUBSCRIBE orders/created", "SEND onOrder"), (channel.Shown(), Assert.Single(channel.Identifier!.Others)));
        Assert.Equal("orders.list", operation.Shown());
        Assert.Empty(operation.Identifier!.Others);
        Assert.Empty(Named(Sent, "SUBSCRIBE orders/created").Identifier!.Others);
        Assert.Null(Named(Sent).Identifier);
    }

    [Theory]
    [InlineData("SEND orders/created", true)]
    [InlineData("SUBSCRIBE orders/created", true)]
    [InlineData("SEND onOrder", true)]
    [InlineData(null, true)]
    [InlineData("SEND onRefund", false)]
    public void A_subscription_covers_a_side_of_a_channel_by_any_of_its_names(string? subscribed, bool covered)
    {
        var target = new SubscriptionTarget(new ApiName("orders-events"), subscribed);

        Assert.Equal(covered, target.Covers(new ApiName("orders-events"), Named(Sent, "SUBSCRIBE orders/created", "SEND onOrder")));
        Assert.Equal(subscribed is null or "SEND orders/created", target.Covers(new ApiName("orders-events"), Named(Sent)));
    }

    [Theory]
    [InlineData("operation", "removed", true)]
    [InlineData("channel", "removed", true)]
    [InlineData("channel", "added", false)]
    [InlineData("message", "removed", false)]
    public void A_channel_removed_is_an_operation_removed(string kind, string sign, bool removed) =>
        Assert.Equal(removed, PaymentsProposal.Change("", "", kind, "", sign, "breaking").RemovesItsOperation());

    [Fact]
    public void The_print_of_a_text_changes_with_any_change_of_it()
    {
        Assert.Equal(ShapePrint.OfText("asyncapi: 3.0.0"), ShapePrint.OfText("asyncapi: 3.0.0"));
        Assert.NotEqual(ShapePrint.OfText("asyncapi: 3.0.0"), ShapePrint.OfText("asyncapi: 3.0.0 "));
    }

    [Fact]
    public void Two_classifications_that_differ_by_what_they_did_not_compare_differ()
    {
        var mark = new ShapeFacts([new ShapeFact(FactPlace.OfSent("orders"), Facet.Of(FacetKind.Unsaid))]);

        Assert.NotEqual(new ClassifiedChanges([]), new ClassifiedChanges([]) { NotCompared = mark });
        Assert.Equal(new ClassifiedChanges([]) { NotCompared = mark }, new ClassifiedChanges([]) { NotCompared = mark });
    }

    /// <summary>No mask hides a field of a message from a partner, so none reads the changes of an Events API; nor those of a GraphQL one, which is open to none.</summary>
    [Theory]
    [InlineData("REST", 1)]
    [InlineData("EVENT", 0)]
    [InlineData("GRAPHQL", 0)]
    public async Task The_published_guides_of_an_Events_or_GraphQL_API_are_not_told_to_the_partners(string protocol, int told)
    {
        var at = new DateTimeOffset(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);
        var change = Removed("property");
        var comparison = PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)), "3.0.0", at,
            [new ChangedOperation(new OperationName(Sent, null), new OperationChanges([change]))]);
        var reviews = new KeptReviews();
        await reviews.RecordAsync(new ApiName("acme-payments"), new MigrationGuideReview(
            MigrationGuideId.Of(comparison, new NamedChange(new OperationName(Sent, null), change)),
            new GuideVerdict(new GuideReviewer(new TeamSpaceId("payments-team"), at), new PublishedGuide(new GuideExplanation("Lisez total."), null))), TestContext.Current.CancellationToken);
        var kept = InternalCatalogue.Of(
            CatalogueEntries.Of([new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.3.0"), new ApiProtocol(protocol)), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(at)))], []),
            new CataloguePass(at, VersionComparisons.Of([comparison])));

        var open = await OpenApis.ReadAsync(PartnerContentOf.Of(new Foundry.UnitTest.Catalogue.NoKeptOperations(), reviews), kept, new ApiName("acme-payments"), Foundry.Domain.Catalogue.PartnerMasks.None, TestContext.Current.CancellationToken);

        Assert.Equal(told, open.Published.Count);
    }

    private static UncomparedPlace Place => new(Sent, Removed("format").Site);

    private static OperationChange Removed(string kind) => PaymentsProposal.Change("sends", "OrderCreated.payload.amount", kind, "", "removed", "breaking");

    private static OperationName Named(OperationKey key, params string[] ids) =>
        Assert.Single(ChangedOperations.ClassifiedBy(new Classification("breaking"), () => [new ComparedChange(key, Removed("property"))],
            [new NamedOperation(new OperationKey("SEND other"), new OperationId("other")), new NamedOperation(key, null), .. ids.Select(id => new NamedOperation(key, new OperationId(id)))])).Name;
}
