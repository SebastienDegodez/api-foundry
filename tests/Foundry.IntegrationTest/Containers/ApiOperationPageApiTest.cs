using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The page of an operation of the portal (EP-001-S04, FR-103, FR-105, NFR-03) against the shared Microcks of the run: the
/// walking skeleton, through the .NET host, its projection at start, which lists acme-payments and keeps the operations its
/// contract describes, and <c>GET /api/portal/apis/{name}/operations/{operation}</c> read by checkout-team.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ApiOperationPageApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string RefundsCreate = "/api/portal/apis/acme-payments/operations/refunds.create";
    private const string Karim = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 40, 0, TimeSpan.Zero);

    // Walking skeleton of S1_Karim lit les champs de refunds.create, leur type en français et les règles du contrat
    [Fact]
    public async Task S1_Walking_skeleton_Karim_reads_the_fields_of_refunds_create_their_type_and_the_rules_of_the_contract()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        using var host = new OperationPageHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var page = await OnceDescribed(client, RefundsCreate, token);

        Assert.Equal(HttpStatusCode.OK, page.Status);
        Assert.Equal(
            ["mockUrl", "name", "operation", "operations", "owner", "stale", "verifiedAt", "version"],
            page.Body.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        var operation = page.Body.GetProperty("operation");
        Assert.Equal(JsonValueKind.Object, operation.ValueKind);
        Assert.Contains("paymentId", operation.GetProperty("fields").EnumerateArray().Select(field => field.GetProperty("name").GetString()));
    }

    /// <summary>
    /// The page once the projection at start described the operation, or as it last answered when the patience of the test
    /// runs out.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Body)> OnceDescribed(HttpClient client, string path, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Body) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, path, Karim);
            using var response = await client.SendAsync(request, token);
            answer = (response.StatusCode, await ContractApiTest.Body(response));
            if (answer.Status == HttpStatusCode.OK && answer.Body.TryGetProperty("operation", out var operation)
                && operation.ValueKind == JsonValueKind.Object && operation.GetProperty("fields").GetArrayLength() > 0)
            {
                return answer;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
        return answer;
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team; its clock
    /// fixed at the pass of 2026-12-09 at 10:40.
    /// </summary>
    private sealed class OperationPageHost(string url) : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Pass))));
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.github.url"] = GitHub,
            ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts",
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
