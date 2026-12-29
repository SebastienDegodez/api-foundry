using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Masks = Foundry.Domain.Catalogue.PartnerMasks;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>
/// A breaking change whose own value, or an alternative on its way, names what a partner may not read (<see cref="OpenPart"/>, FR-607,
/// FR-609): the partner is told of it all the same, without that value or that alternative, and the owner team counts it. The name of
/// a field makes the contract: it stays.
/// </summary>
public sealed class InternalNamesInChangesTest
{
    private static readonly OperationName Refunds = new(new OperationKey("POST /refunds"), new OperationId("refunds.create"));
    private static readonly DateTimeOffset Reviewed = new(2026, 12, 16, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("body.reason", "CUSTOMER", "body.reason", "CUSTOMER")]
    [InlineData("body.reason", "CHECKOUT_SERVICE", "body.reason", "")]
    [InlineData("body.method.[oneOf].CheckoutService.iban", "", "body.method.iban", "")]
    [InlineData("body.method.[anyOf].CheckoutService", "CheckoutService", "body.method", "")]
    [InlineData("body.method.[oneOf].Transfer.origin.[oneOf].CheckoutService", "string", "body.method.[oneOf].Transfer.origin", "string")]
    [InlineData("body.method.[oneOf].Transfer.iban", "", "body.method.[oneOf].Transfer.iban", "")]
    [InlineData("body.checkoutService", "", "body.checkoutService", "")]
    [InlineData("body.checkoutService.[oneOf].Transfer", "", "body.checkoutService.[oneOf].Transfer", "")]
    public void A_change_that_writes_an_internal_name_is_told_without_it_and_is_counted(string location, string value, string left, string valueLeft)
    {
        var (open, version) = (OpenPart.Of(MaskableContract.Of([]), Masks.None), Version(location, value));
        var names = InternalNames.Of(["checkout-service"], []);

        var told = Assert.Single(open.Shown(version, names));

        Assert.Equal(PaymentsProposal.Change("request", left, "enum-value", valueLeft, "removed", "breaking"), told.Change.Change);
        Assert.Equal(Refunds, told.Change.Operation);
        Assert.Equal("Adaptez.", told.Guide.Text.Explanation);
        Assert.Equal((location, value) == (left, valueLeft) ? 0 : 1, open.Withheld(version, names).Count());
    }

    [Fact]
    public void When_the_names_cannot_be_read_a_change_is_told_without_its_value_nor_its_alternatives()
    {
        var told = Assert.Single(OpenPart.Of(MaskableContract.Of([]), Masks.None).Shown(Version("body.method.[oneOf].Transfer.kind", "CUSTOMER"), InternalNames.Unreadable));

        Assert.Equal(PaymentsProposal.Change("request", "body.method.kind", "enum-value", "", "removed", "breaking"), told.Change.Change);
        Assert.Null(told.Guide.Text.Explanation);
    }

    private static PublishedVersion Version(string location, string value)
    {
        var change = PaymentsProposal.Change("request", location, "enum-value", value, "removed", "breaking");
        var proposal = PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)), "3.0.0", Reviewed, [new ChangedOperation(Refunds, new OperationChanges([change]))]);
        var guide = new PublishedGuide(new GuideExplanation("Adaptez."), null);
        return new(new ComparedRelease(proposal, null), [new PublishedChange(new NamedChange(Refunds, change),
            new MigrationGuideReview(new MigrationGuideId("3f9c2a71b04e8d15"), new GuideVerdict(new GuideReviewer(new TeamSpaceId("payments-team"), Reviewed), guide)))]);
    }
}
