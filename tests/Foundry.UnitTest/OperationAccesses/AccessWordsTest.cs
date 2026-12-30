using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.OperationAccesses;

/// <summary>The words of each access a contract may declare, the same as those of the page (webui <c>accesses.test.ts</c>): one Foundry has no word for is said as written.</summary>
public sealed class AccessWordsTest
{
    [Theory]
    [InlineData("http Bearer", "Bearer token (Authorization header)")]
    [InlineData("http digest", "HTTP authentication digest")]
    [InlineData("apiKey cookie sid", "Key in a cookie (sid)")]
    [InlineData("undefined Partner access", "Partner access, not defined in the contract")]
    [InlineData("apiKey user", "Key in place of the user name")]
    [InlineData("apiKey password", "Key in place of the password")]
    [InlineData("userPassword", "User name and password")]
    [InlineData("X509", "Client certificate (X.509)")]
    [InlineData("symmetricEncryption", "Symmetric encryption")]
    [InlineData("asymmetricEncryption", "Asymmetric encryption")]
    [InlineData("plain", "User name and password (SASL PLAIN)")]
    [InlineData("scramSha256", "User name and password (SASL SCRAM-SHA-256)")]
    [InlineData("scramSha512", "User name and password (SASL SCRAM-SHA-512)")]
    [InlineData("gssapi", "Kerberos (SASL GSSAPI)")]
    [InlineData("apiKey", "apiKey")]
    [InlineData("apiKey  X-Key", "apiKey  X-Key")]
    [InlineData("magic wand", "magic wand")]
    public void Each_access_is_said_in_words(string access, string words) =>
        Assert.Equal(words, new MessagesOperationContextWording().Said(AccessWords.Choice([access], optional: false), Language.English));

    [Fact]
    public void Only_what_the_contract_may_name_elsewhere_is_a_name() => Assert.Equal(
        ["Authorization", "digest", "X-Key", "", "Partner access"],
        AccessWords.NamesIn(["http Bearer", "http digest + apiKey header X-Key", "oauth2", "undefined Partner access"]));
}
