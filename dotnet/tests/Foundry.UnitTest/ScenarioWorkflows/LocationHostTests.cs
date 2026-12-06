using Foundry.Application.Shared.Design;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// A <c>Location</c> links two operations of the contract only when it names a resource of the host the exchange reached
/// (E3.4): a path, or an absolute URL on that host. Port of LocationHostTest.java.
/// </summary>
public sealed class LocationHostTests
{
    [Theory]
    [InlineData("/orders/A", null, true)]
    [InlineData("/orders/A", "api.shop.test", true)]
    [InlineData("//evil.test/orders/A", "api.shop.test", false)]
    [InlineData("https://api.shop.test/orders/A", "api.shop.test", true)]
    [InlineData("https://API.shop.test:8443/orders/A", "api.shop.test:8443", true)]
    [InlineData("https://api.shop.test/orders/A", null, false)]
    [InlineData("https://other.test/orders/A", "api.shop.test", false)]
    [InlineData("orders/A", "api.shop.test", false)]
    [InlineData("https://api.shop.test /x", "api.shop.test", false)]
    [InlineData("urn:orders:A", "api.shop.test", false)]
    [InlineData("//api.shop.test/orders/A", "api.shop.test", true)]
    [InlineData("//api.shop.test:8443/orders/A", "api.shop.test:8443", true)]
    [InlineData("//evil.test/orders/A", null, false)]
    [InlineData("http://[::1]:8080/orders/A", "[::1]:8080", true)]
    [InlineData("http://[::1]/orders/A", "[::2]", false)]
    [InlineData("http://[::1]/orders/A", "::1", false)]
    public void ALocationNamesAResourceOfTheHostTheExchangeReached(string location, string? host, bool own) =>
        Assert.Equal(own, WorkflowLinkSources.OnItsHost(location, host));
}
