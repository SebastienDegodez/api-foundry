using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The call of a trial stays under the mock of the API (EP-001-S08, FR-105: « aucune autre adresse acceptée »): the address
/// of the mock, then the path and the query string of the request of the example; a request that would leave the mock gives
/// no call. No acceptance criterion sends a path out of the mock: this guard is pinned here.
/// </summary>
public sealed class MockCallTest
{
    private static readonly Uri Mock = new("https://microcks.acme.internal/rest/acme-payments/2.3.0");

    [Theory]
    [InlineData("/refunds", "", "https://microcks.acme.internal/rest/acme-payments/2.3.0/refunds")]
    [InlineData("/payments/pay_31Fz9c/capture", "mode=full", "https://microcks.acme.internal/rest/acme-payments/2.3.0/payments/pay_31Fz9c/capture?mode=full")]
    [InlineData("/payments/pay%201%2F2", "", "https://microcks.acme.internal/rest/acme-payments/2.3.0/payments/pay%201%2F2")]
    [InlineData("/", "", "https://microcks.acme.internal/rest/acme-payments/2.3.0/")]
    public void The_call_is_the_address_of_the_mock_then_the_path_and_the_query_of_the_request(string path, string query, string address)
    {
        Assert.Equal(new Uri(address), MockCall.Within(Mock, new RequestAddress(path, query))?.Address);
    }

    [Theory]
    [InlineData("https://recette.acme.internal/refunds", "")]
    [InlineData("//recette.acme.internal/refunds", "")]
    [InlineData("refunds", "")]
    [InlineData("", "")]
    [InlineData("/../../acme-orders/1.0.0/orders", "")]
    [InlineData("/refunds/../../../2.4.0/refunds", "")]
    [InlineData("/%2e%2e/2.4.0/refunds", "")]
    [InlineData("/./refunds", "")]
    [InlineData("/refunds\\..\\..\\admin", "")]
    [InlineData("/refunds?redirect=https://recette.acme.internal", "")]
    [InlineData("/refunds#https://recette.acme.internal", "")]
    [InlineData("/refunds", "page=1#https://recette.acme.internal")]
    public void A_request_that_would_leave_the_mock_gives_no_call(string path, string query)
    {
        Assert.Null(MockCall.Within(Mock, new RequestAddress(path, query)));
    }
}
