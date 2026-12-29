using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Masks = Foundry.Domain.Catalogue.PartnerMasks;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>
/// A breaking change whose own value, or an alternative on its way, names what a partner may not read (<see cref="OpenPart"/>, FR-607,
/// FR-609): it is not told, as one that names what is masked, and the owner team counts it. A change that writes nothing beside its
/// place is told whatever happens to the names.
/// </summary>
public sealed class InternalNamesInChangesTest
{
    private static readonly OperationName Refunds = new(new OperationKey("POST /refunds"), new OperationId("refunds.create"));
    private static readonly DateTimeOffset Reviewed = new(2026, 12, 16, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("body.reason", "CUSTOMER", true)]
    [InlineData("body.reason", "CHECKOUT_SERVICE", false)]
    [InlineData("body.method.[oneOf].CheckoutService.iban", "", false)]
    // The name of a field makes the contract: it stays.
    [InlineData("body.checkoutService", "", true)]
    public void A_change_that_writes_an_internal_name_is_not_told_and_is_counted(string location, string value, bool told)
    {
        var (open, version) = (OpenPart.Of(MaskableContract.Of([]), Masks.None), Version(location, value));
        var names = InternalNames.Of(["checkout-service"], []);

        Assert.Equal(told ? 1 : 0, open.Shown(version, names).Count());
        Assert.Equal(told ? 0 : 1, open.Withheld(version, names).Count());
    }

    [Theory]
    [InlineData("CUSTOMER", 0)]
    [InlineData("", 1)]
    public void When_the_names_cannot_be_read_only_a_change_that_writes_a_value_is_not_told(string value, int told) =>
        Assert.Equal(told, OpenPart.Of(MaskableContract.Of([]), Masks.None).Shown(Version("body.reason", value), InternalNames.Unreadable).Count());

    private static PublishedVersion Version(string location, string value)
    {
        var change = PaymentsProposal.Change("request", location, "enum-value", value, "removed", "breaking");
        var proposal = PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)), "3.0.0", Reviewed, [new ChangedOperation(Refunds, new OperationChanges([change]))]);
        var guide = new PublishedGuide(new GuideExplanation("Adaptez."), null);
        return new(new ComparedRelease(proposal, null), [new PublishedChange(new NamedChange(Refunds, change),
            new MigrationGuideReview(new MigrationGuideId("3f9c2a71b04e8d15"), new GuideVerdict(new GuideReviewer(new TeamSpaceId("payments-team"), Reviewed), guide)))]);
    }
}
