using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The call of a trial stays under the mock of its API (EP-001-S08, « aucune autre adresse acceptée »): the route of the
/// example follows the address of the mock, and a route that would leave it gives no call. Extracted: a defensive guard no
/// acceptance criterion reaches, no example of the scenarios sending a path out of the mock.
/// </summary>
public sealed class MockCallTest
{
    private static readonly Uri Mock = new("https://microcks.acme.internal/rest/acme-payments/2.3.0");

    [Theory]
    [InlineData("/refunds", "", "https://microcks.acme.internal/rest/acme-payments/2.3.0/refunds")]
    [InlineData("/payments/pay_31Fz9c/capture", "notify=true", "https://microcks.acme.internal/rest/acme-payments/2.3.0/payments/pay_31Fz9c/capture?notify=true")]
    [InlineData("/files/..%2Fa", "", "https://microcks.acme.internal/rest/acme-payments/2.3.0/files/..%2Fa")]
    public void A_route_under_the_mock_follows_its_address(string path, string query, string address) =>
        Assert.Equal(address, MockCall.Of(Mock, new ExampleRoute(path, query))?.Address.AbsoluteUri);

    [Theory]
    [InlineData("", "")]
    [InlineData("refunds", "")]
    [InlineData("https://production.acme.internal/refunds", "")]
    [InlineData("//production.acme.internal/refunds", "")]
    [InlineData("/../../acme-ledger/1.0.0/entries", "")]
    [InlineData("/refunds/./..", "")]
    [InlineData("/%2e%2e/%2E%2E/admin", "")]
    [InlineData("/refunds\\..\\..", "")]
    [InlineData("/refunds?status=pending", "")]
    [InlineData("/refunds#top", "")]
    [InlineData("/refunds", "a=1#top")]
    public void A_route_that_would_leave_the_mock_gives_no_call(string path, string query) =>
        Assert.Null(MockCall.Of(Mock, new ExampleRoute(path, query)));
}
