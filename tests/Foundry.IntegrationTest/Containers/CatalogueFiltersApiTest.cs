using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The filters of the catalogue of the portal (EP-001-S02, FR-101) against the shared Microcks of the run: the walking
/// skeleton, through the .NET host, its projection at start and <c>GET /api/portal/catalogue?scope=mine</c>, the caller's
/// teams read from the groups of their identity.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueFiltersApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Catalogue = "/api/portal/catalogue";
    private const string Lucas = "checkout-team,payments-team";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    // Walking skeleton of S1_Une personne trouve sous « Mes API » les API de ses équipes, jamais celles du groupe d'administration
    [Fact]
    public async Task S1_Walking_skeleton_Lucas_finds_under_my_APIs_the_API_of_his_teams_alone()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(Contract("acme-payments-2.3.0.yaml"));
        infrastructure.Microcks.ImportAsMainArtifact(Contract("acme-geo-1.3.0.yaml"));
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync("https://github.com/acme/payments-contracts/raw/main/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();
        await OnceProjected(client, ["acme-payments", "acme-geo"], token);

        using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue + "?scope=mine", Lucas);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var apis = (await ContractApiTest.Body(response)).GetProperty("apis");
        Assert.Equal(JsonValueKind.Array, apis.ValueKind);
        Assert.Equal(["acme-payments"], apis.EnumerateArray().Select(api => api.GetProperty("name").GetString()));
    }

    private static string Contract(string file) => SharedInfrastructure.Simulation("reference/api-catalogue/" + file);

    /// <summary>Waits until the projection at start of the host lists these APIs, or the patience of the test runs out.</summary>
    private static async Task OnceProjected(HttpClient client, string[] names, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, Lucas);
            using var response = await client.SendAsync(request, token);
            var listed = response.StatusCode == HttpStatusCode.OK && (await ContractApiTest.Body(response)).TryGetProperty("apis", out var apis)
                ? apis.EnumerateArray().Select(api => api.GetProperty("name").GetString()).ToList()
                : [];
            if (names.All(listed.Contains))
            {
                return;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team, its clock
    /// fixed (the date of the pass).
    /// </summary>
    private sealed class CatalogueHost(string url) : FoundryHost
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Now))));
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts",
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
