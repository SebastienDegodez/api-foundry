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
