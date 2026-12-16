using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The reading of the requests of the examples Microcks imported, in the real Microcks of the run (FR-104, EP-001-S08):
/// Test design reads the messages of a REST service (<c>GET /api/services/{name}:{version}?messages=true</c>), the catalogue
/// translates each request, its path resolved with the parameters of its path, the others in its query string, its headers
/// and its body as Microcks imported them.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksExampleRequestsTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    [Fact]
    public async Task The_request_of_an_example_is_read_with_its_path_resolved_its_query_its_headers_and_its_body()
    {
        var cancellation = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/acme-captures-1.0.0.yaml"), "acme-captures-1.0.0.yaml");

        var requests = await Reader().RequestsOfAsync(ApiIdentity.Of("acme-captures", "1.0.0"), cancellation);

        var capture = Assert.Single(requests);
        Assert.Equal((new OperationKey("POST /payments/{paymentId}/capture"), "capture-totale", "POST", "/payments/pay_31Fz9c/capture", "mode=full", "{\"fee\":120}"),
            (capture.Operation, capture.Example, capture.Method, capture.Path, capture.Query, capture.Body));
        Assert.Equal("trace-42", capture.Headers["X-Trace"]);
        Assert.Equal("application/json", capture.Headers["Content-Type"]);
    }

    [Fact]
    public async Task A_version_Microcks_does_not_hold_has_no_request()
    {
        var cancellation = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/acme-captures-1.0.0.yaml"), "acme-captures-1.0.0.yaml");

        Assert.Empty(await Reader().RequestsOfAsync(ApiIdentity.Of("acme-captures", "9.9.9"), cancellation));
    }

    [Fact]
    public async Task Microcks_not_answering_is_the_catalogue_s_own_refusal()
    {
        var unreachable = new TestDesignExampleRequests(new ImportedExampleRequestsOfDesign(
            new MicrocksRestExampleRequests(new Uri("http://127.0.0.1:1"), TimeSpan.FromSeconds(2), MicrocksServiceAccount.Anonymous())));

        await Assert.ThrowsAsync<CatalogueMicrocksUnavailableException>(() => unreachable.RequestsOfAsync(ApiIdentity.Of("acme-captures", "1.0.0"), TestContext.Current.CancellationToken));
    }

    private TestDesignExampleRequests Reader() => new(new ImportedExampleRequestsOfDesign(
        new MicrocksRestExampleRequests(infrastructure.Microcks.GetHttpEndpoint(), TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous())));
}
