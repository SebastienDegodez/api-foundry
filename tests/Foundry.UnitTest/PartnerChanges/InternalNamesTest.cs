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
    public void A_text_that_writes_one_tells_it(string text) => Assert.True(Names.ToldBy(text));

    [Theory]
    [InlineData("client.Refunds.PostAsync")]
    [InlineData("acme-payments change")]
    [InlineData("Envoyez reason.")]
    public void A_text_that_writes_what_the_partners_read_tells_nothing(string text) => Assert.False(Names.ToldBy(text));

    [Fact]
    public void The_names_a_team_declares_are_those_of_its_services_and_its_own() =>
        Assert.Equal(["cart-service", "cart-team"], ServiceTeams.Of([new ServiceDeclaration(new ServiceName("cart-service"), new TeamSpaceId("cart-team"))]).Names());
}
