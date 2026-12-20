using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The catalogue's translation of the requests of the examples Test design publishes (EP-001-S08, EP-001-S22): the request
/// as it is, and the response of the example when Microcks gives its status, none otherwise.
/// </summary>
public sealed class TestDesignExampleRequestsTest
{
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");

    [Fact]
    public async Task Each_request_keeps_the_response_of_its_example_and_none_when_Microcks_gives_no_status()
    {
        var published = new PublishedRequests(
            new PublishedExampleRequest("POST /refunds", "partiel", "POST", "/refunds", string.Empty, new Dictionary<string, string>(), """{"amount":2500}""")
            {
                ResponseStatus = "201",
                ResponseBody = """{"refundId":"rf_7HK2Qa"}""",
            },
            new PublishedExampleRequest("POST /refunds", "sans-reponse", "POST", "/refunds", "a=1", new Dictionary<string, string>(), string.Empty)
            {
                ResponseStatus = string.Empty,
                ResponseBody = string.Empty,
            });

        var requests = await new TestDesignExampleRequests(published).RequestsOfAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(
            [("partiel", """{"amount":2500}""", (ImportedExampleResponse?)new ImportedExampleResponse("201", """{"refundId":"rf_7HK2Qa"}""")), ("sans-reponse", string.Empty, null)],
            requests.Select(request => (request.Example, request.Body, request.Response)));
        Assert.Equal("a=1", requests[1].Query);
    }

    private sealed class PublishedRequests(params PublishedExampleRequest[] requests) : IDesignImportedExampleRequests
    {
        public ValueTask<IReadOnlyList<PublishedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<PublishedExampleRequest>>(requests);
    }
}
