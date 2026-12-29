using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The context of an operation for an agent (EP-002-S01, FR-201, NFR-05) against the shared Microcks of the run: the
/// walking skeleton, through the .NET host, its projection at start, which lists acme-payments and keeps the operations its
/// contract describes, and <c>GET /api/portal/apis/{name}/operations/{operation}/context.md</c> read by checkout-team, in
/// French.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class OperationContextApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string RefundsCreate = "/api/portal/apis/acme-payments/operations/refunds.create";
    private const string Karim = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

    // Walking skeleton of S1_L'agent de Karim lit à son adresse le Markdown de refunds.create, au même contenu que sa page
    [Fact]
    public async Task S1_Walking_skeleton_the_agent_of_Karim_reads_the_Markdown_of_refunds_create_at_its_address()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        using var host = new OperationContextHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();
        await OnceDescribed(client, RefundsCreate, token);

        using var request = ContractApiTest.Request(HttpMethod.Get, RefundsCreate + "/context.md", Karim);
        request.Headers.Add("Accept-Language", "fr");
        using var response = await client.SendAsync(request, token);
        var context = await response.Content.ReadAsStringAsync(token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/markdown", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains("\nvérifié le 2026-12-09 10:20 UTC\n", context, StringComparison.Ordinal);
    }

    /// <summary>The page once the projection at start described the operation, or as it last answered when the patience of the test runs out.</summary>
    private static async Task OnceDescribed(HttpClient client, string path, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, path, Karim);
            using var response = await client.SendAsync(request, token);
            var body = await ContractApiTest.Body(response);
            if (response.StatusCode == HttpStatusCode.OK && body.TryGetProperty("operation", out var operation)
                && operation.ValueKind == JsonValueKind.Object && operation.GetProperty("fields").GetArrayLength() > 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team, its clock
    /// fixed at the pass of 2026-12-09 at 10:20, the Microcks the browser reaches at <c>https://microcks.acme.internal</c>.
    /// </summary>
    private sealed class OperationContextHost(string url) : FoundryHost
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
            ["foundry.microcks.console-url"] = "https://microcks.acme.internal/",
            ["foundry.github.url"] = GitHub,
            ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts",
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
