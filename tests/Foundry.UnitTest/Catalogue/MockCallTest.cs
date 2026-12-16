using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The call of the trial of an example on the mock of its API (EP-001-S08, FR-105): the address of the mock, then the path
/// and the query string of the request of the example, and nowhere else. No scenario sends a path out of the mock: this
/// guard keeps the server from relaying a trial anywhere but under <c>/rest/{api}/{version}</c>.
/// </summary>
public sealed class MockCallTest
{
    private static readonly MockAddress Mock = MockAddress.Of(new Uri("https://microcks.acme.internal"), ApiIdentity.Of("acme-payments", "2.3.0"));

    [Theory]
    [InlineData("/refunds", "", "https://microcks.acme.internal/rest/acme-payments/2.3.0/refunds")]
    [InlineData("/payments/pay_31Fz9c/capture", "mode=full", "https://microcks.acme.internal/rest/acme-payments/2.3.0/payments/pay_31Fz9c/capture?mode=full")]
    [InlineData("/refunds/rf%201042", "", "https://microcks.acme.internal/rest/acme-payments/2.3.0/refunds/rf%201042")]
    public void The_call_is_the_path_and_the_query_of_the_example_under_the_mock(string path, string query, string address)
    {
        Assert.Equal(address, MockCall.Of(Mock, path, query)?.Address.AbsoluteUri);
    }

    [Theory]
    [InlineData("/../admin", "")]
    [InlineData("/refunds/..", "")]
    [InlineData("/refunds/%2e%2e/%2E%2E/api", "")]
    [InlineData("/./refunds", "")]
    [InlineData("//evil.example/refunds", "")]
    [InlineData("https://evil.example/refunds", "")]
    [InlineData("refunds", "")]
    [InlineData("/refunds%2F..%2F..", "")]
    [InlineData("/refunds\\..\\..", "")]
    [InlineData("/refunds?redirect=1", "")]
    [InlineData("/refunds#top", "")]
    [InlineData("/refunds\r\nHost: evil", "")]
    [InlineData("/refunds", "a=1#top")]
    public void A_path_that_would_leave_the_mock_is_no_call(string path, string query)
    {
        Assert.Null(MockCall.Of(Mock, path, query));
    }
}
