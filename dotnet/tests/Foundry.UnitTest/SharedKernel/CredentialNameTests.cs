using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>Whether a field name names a credential (§11 Données), glued forms included. Port of CredentialNameTest.java.</summary>
public sealed class CredentialNameTests
{
    [Theory]
    [InlineData("password")]
    [InlineData("user.password")]
    [InlineData("newPassword2")]
    [InlineData("client_secret")]
    [InlineData("x-api-key")]
    [InlineData("userPwd")]
    [InlineData("card.cvv")]
    [InlineData("user.pwd")]
    [InlineData("userpwd")]
    [InlineData("loginpwd")]
    [InlineData("login.userpwd")]
    [InlineData("x.USERPWD")]
    [InlineData("newpwd")]
    [InlineData("ADMINPWD")]
    [InlineData("pins")]
    [InlineData("p.in")]
    [InlineData("user.o.tp")]
    public void NamesACredentialWhateverItsSeparators(string name) => Assert.True(new CredentialName(name).IsCredential(), name);

    [Theory]
    [InlineData("shipping")]
    [InlineData("options")]
    [InlineData("order.status")]
    [InlineData("footprint")]
    [InlineData("customer.id")]
    [InlineData("spinner")]
    [InlineData("setup wdio")]
    [InlineData("| setup wdio |")]
    [InlineData("setup.wdio")]
    [InlineData("stop.wd")]
    [InlineData("backup wdir")]
    [InlineData("Backup wdir")]
    [InlineData("Group wdl")]
    [InlineData("cwd")]
    public void AShortCredentialWordInsideALongerWordMeansNothing(string name) => Assert.False(new CredentialName(name).IsCredential(), name);
}
