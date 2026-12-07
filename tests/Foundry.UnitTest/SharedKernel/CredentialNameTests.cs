using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>Whether a field name names a credential (§11 Données), glued forms included.</summary>
public sealed class CredentialNameTests
{
    [Theory]
    [InlineData("card.cvv")]
    [InlineData("login.userpwd")]
    [InlineData("x.USERPWD")]
    [InlineData("pins")]
    [InlineData("p.in")]
    [InlineData("user.o.tp")]
    public void NamesACredentialWhateverItsSeparators(string name) => Assert.True(new CredentialName(name).IsCredential(), name);

    [Theory]
    [InlineData("| setup wdio |")]
    public void AShortCredentialWordInsideALongerWordMeansNothing(string name) => Assert.False(new CredentialName(name).IsCredential(), name);
}
