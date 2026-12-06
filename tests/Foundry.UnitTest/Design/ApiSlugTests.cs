using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>File-name stem of an API: the rule's separators and casing beyond the « API Pastry 2.0 » example of the scenarios. Port of ApiSlugTest.java.</summary>
public sealed class ApiSlugTests
{
    [Theory]
    [InlineData("API Pastry", "2.0", "api-pastry-2.0")]
    [InlineData("API Pastry - 2.0", "2.0.0", "api-pastry-2.0-2.0.0")]
    [InlineData("  (Order) API", "1.3", "order-api-1.3")]
    public void JoinsTheLowerCaseWordsOfNameAndVersion(string apiName, string apiVersion, string slug) =>
        Assert.Equal(new ApiSlug(slug), ApiSlug.Of(ApiIdentity.Of(apiName, apiVersion)));

    [Fact]
    public void ReadsOnlyAsciiLettersAndDigitsAsWordCharactersLikeJavaAlnum() =>
        Assert.Equal(new ApiSlug("p-tisserie-2.0"), ApiSlug.Of(ApiIdentity.Of("Pâtisserie", "2.0")));
}
