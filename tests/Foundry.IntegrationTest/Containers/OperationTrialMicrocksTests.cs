using System.Text.Json.Nodes;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105) against the shared Microcks of the run, the
/// test contract of tests/Resources/reference/mock-trial imported: the requests of the examples Microcks imported, read
/// with reads only through Test design's published query.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class OperationTrialMicrocksTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Contract = "acme-payments-2.3.0.yaml";

    [Fact]
    public async Task The_request_of_each_example_Microcks_imported_is_read_with_its_verb_path_headers_and_body()
    {
        var token = TestContext.Current.CancellationToken;
        try
        {
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/mock-trial/" + Contract), Contract);
            var design = new ImportedExampleRequestsOfDesign(
                new MicrocksExampleRequests(infrastructure.Microcks.GetHttpEndpoint(), TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous()));

            var requests = await design.RequestsOfAsync(ApiIdentity.Of("acme-payments", "2.3.0"), token);

            Assert.Equal(["devise-inconnue", "remboursement-nominal", "remboursement-partiel"], requests.Select(request => request.Example).Order(StringComparer.Ordinal));
            var nominal = Assert.Single(requests, request => request.Example == "remboursement-nominal");
            Assert.Equal(("POST /refunds", "POST", "/refunds", string.Empty), (nominal.Operation, nominal.Method, nominal.Path, nominal.Query));
            Assert.Equal("application/json", nominal.Headers["Content-Type"]);
            var body = JsonNode.Parse(nominal.Body)!.AsObject();
            Assert.Equal(("pay_31Fz9c", 4990L, "EUR"), ((string?)body["paymentId"], (long?)body["amount"], (string?)body["currency"]));
            Assert.Empty(await design.RequestsOfAsync(ApiIdentity.Of("acme-payments", "9.9.9"), token));
        }
        finally
        {
            // The other tests of the run read acme-payments from its reference contract, without the examples of the trial.
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/" + Contract), Contract);
        }
    }
}
