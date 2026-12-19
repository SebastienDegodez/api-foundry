using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The team context a person consented their agent for (FR-205): bounded at each reading by the team spaces the person
/// belongs to now; any other name opens none.
/// </summary>
public sealed class AgentConsentTests
{
    private static readonly TeamSpaceId Checkout = new("checkout-team");
    private static readonly TeamSpaceId Loyalty = new("loyalty");

    [Fact]
    public void A_space_the_person_left_since_the_consent_opens_no_context()
    {
        var consent = new AgentConsent(Checkout, [Loyalty]);

        Assert.Empty(consent.Readable());
        Assert.Null(consent.Opens(null));
        Assert.Null(consent.Opens("checkout-team"));
    }

    [Fact]
    public void A_token_that_names_no_space_opens_no_context()
    {
        var consent = new AgentConsent(null, [Checkout, Loyalty]);

        Assert.Empty(consent.Readable());
        Assert.Null(consent.Opens("loyalty"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("checkout-team")]
    public void The_consented_space_is_opened_by_its_name_or_by_none(string? asked) =>
        Assert.Equal(Checkout, new AgentConsent(Checkout, [Loyalty, Checkout]).Opens(asked));

    [Theory]
    [InlineData("loyalty")]
    [InlineData("CHECKOUT-TEAM")]
    [InlineData("equipe-fantome")]
    public void Any_other_name_opens_no_context(string asked)
    {
        var consent = new AgentConsent(Checkout, [Checkout, Loyalty]);

        Assert.Equal([Checkout], consent.Readable());
        Assert.Null(consent.Opens(asked));
    }

    [Fact]
    public void A_team_space_listed_twice_is_readable_once() =>
        Assert.Equal([Checkout], new AgentConsent(Checkout, [Checkout, Checkout]).Readable());
}
