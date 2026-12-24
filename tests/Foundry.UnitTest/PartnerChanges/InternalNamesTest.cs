using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>The names of the company a text for the partners may not hold (<see cref="InternalNames"/>, FR-607): written in any usual form, but one the partners read of the API.</summary>
public sealed class InternalNamesTest
{
    private static readonly InternalNames Names = InternalNames.Of(
        ["payments-team", "checkout-service", "refunds", "payments", .. InternalNames.NamesOf(new RepositoryName(Forge.GitHub, "acme/payments-contracts"))],
        ["acme-payments", "refunds"]);

    [Theory]
    [InlineData("Demandez à payments-team.")]
    [InlineData("voir CheckoutService")]
    [InlineData("voir acme/payments-contracts")]
    [InlineData("voir payments-contracts")]
    [InlineData("client.Payments.PostAsync")]
    // The usual forms of C#, of an address and of HTML, and an accent.
    [InlineData("voir ICheckoutService")]
    [InlineData("voir CheckoutService2")]
    [InlineData("voir V2CheckoutService")]
    [InlineData("voir CHECKOUT_SERVICE")]
    [InlineData("voir /docs/checkout%2Dservice")]
    [InlineData("voir checkout&#45;service")]
    [InlineData("voir Chéckout service")]
    public void A_text_that_writes_one_tells_it(string text) => Assert.True(Names.ToldBy(text));

    [Theory]
    [InlineData("client.Refunds.PostAsync")]
    [InlineData("acme-payments change")]
    [InlineData("Envoyez reason.")]
    // Capitals only start a word when a small letter follows the last one, and a longer word is another one.
    [InlineData("XPAYMENTS")]
    [InlineData("repayments")]
    public void A_text_that_writes_what_the_partners_read_tells_nothing(string text) => Assert.False(Names.ToldBy(text));

    [Fact]
    public void When_the_names_cannot_be_read_any_text_may_hold_one() => Assert.True(InternalNames.Unreadable.ToldBy("Envoyez reason."));
}
