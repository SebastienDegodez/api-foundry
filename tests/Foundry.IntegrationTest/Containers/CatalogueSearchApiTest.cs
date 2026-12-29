using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The search of the catalogue of the portal (EP-001-S05, FR-106) against the shared Microcks of the run: the walking
/// skeleton, through the .NET host, its projection at start, which lists acme-payments and keeps the operations its contract
/// describes, and <c>GET /api/portal/search?q=</c> read by checkout-team. acme-payments is imported as the page of its
/// operations imports it: the shared Microcks keeps one fixture per API and version.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueSearchApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Karim = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Pass = new(2026, 12, 13, 10, 40, 0, TimeSpan.Zero);

    // Walking skeleton of S1_Karim trouve acme-payments par un mot de son nom, avec son équipe et sa version
    [Fact]
    public async Task S1_Walking_skeleton_Karim_finds_acme_payments_by_a_word_of_its_name()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        using var host = new SearchHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var answer = await OnceFound(client, "/api/portal/search?q=payments", "acme-payments", token);

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.Equal(["results", "total"], answer.Body.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        var api = Assert.Single(answer.Body.GetProperty("results").EnumerateArray(),
            result => result.GetProperty("kind").GetString() == "api" && result.GetProperty("api").GetString() == "acme-payments");
        Assert.Equal(
            ["api", "divergences", "field", "importedAt", "kind", "operation", "owner", "protocol", "score", "skill", "version"],
            api.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
    }

    /// <summary>The search once the projection at start found the API, or as it last answered when the patience of the test runs out.</summary>
    private static async Task<(HttpStatusCode Status, JsonElement Body)> OnceFound(HttpClient client, string path, string name, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Body) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, path, Karim);
            using var response = await client.SendAsync(request, token);
            answer = (response.StatusCode, await ContractApiTest.Body(response));
            if (answer.Status == HttpStatusCode.OK && answer.Body.TryGetProperty("results", out var results)
                && results.EnumerateArray().Any(result => result.GetProperty("api").GetString() == name))
            {
                return answer;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
        return answer;
    }

    /// <summary>The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team, its clock fixed at the pass.</summary>
    private sealed class SearchHost(string url) : FoundryHost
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
