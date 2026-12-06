using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>What a correction teaches the memory of a team space (E4.2, §11 Données): the field and the value, or nothing. Port of LearnedValueTest.java.</summary>
public sealed class LearnedValueTests
{
    private static readonly LearnedValue Customer = LearnedValue.Named("customer.id", "CUS-20931")!;

    [Fact]
    public void ACorrectionTeachesItsFieldAndItsValue()
    {
        Assert.Equal(Customer, LearnedValue.Corrected("response.body[0].customer.id", "\"CUS-20931\""));
    }

    [Fact]
    public void ACorrectionOfACredentialOrOutOfAPlaceOrOfAnObjectTeachesNothing()
    {
        Assert.Null(LearnedValue.Corrected("request.body.user.password", "\"Secret123\""));
        Assert.Null(LearnedValue.Corrected("request.headers.id", "\"CUS-20931\""));
        Assert.Null(LearnedValue.Corrected("request.body.customer", "{\"id\":\"CUS-20931\"}"));
    }

    [Fact]
    public void AValueIsNamedByItsFieldAndItsTextWithinBounds()
    {
        Assert.Equal(Customer, LearnedValue.Named("customer.id", "CUS-20931"));
        Assert.Null(LearnedValue.Named("customer id", "CUS-20931"));
        Assert.Null(LearnedValue.Named("customer.id", null));
        Assert.Null(LearnedValue.Named(null, "CUS-20931"));
    }

    /// <summary>.NET only (§11 Données): a learned value that could never be taught cannot be built either, even by name.</summary>
    [Fact]
    public void ACredentialFieldOrAnUnsafeValueIsNeverALearnedValue()
    {
        Assert.Null(LearnedValue.Named("user.password", "Secret123"));
        Assert.Null(LearnedValue.Named("customer.id", "ghp_aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"));
        Assert.Null(LearnedValue.Named("customer.id", "***"));
    }
}
