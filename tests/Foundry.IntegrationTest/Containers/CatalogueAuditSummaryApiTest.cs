using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The dated summary of the audit on each card of the catalogue (EP-001-S03, FR-102, NFR-03) against the shared Microcks of
/// the run: the walking skeleton, through the .NET host, its projection at start, which audits the contract of acme-payments
/// with the ruleset of payments-team (its team space in the test team folders), and <c>GET /api/portal/catalogue</c> read
/// by checkout-team.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueAuditSummaryApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Catalogue = "/api/portal/catalogue";
    private const string Karim = "checkout-team";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    // Walking skeleton of S1_Karim voit sur la carte d'une API d'une autre équipe le résumé daté de son dernier audit
    [Fact]
    public async Task S1_Walking_skeleton_Karim_sees_on_the_card_of_an_API_of_another_team_the_dated_summary_of_its_last_audit()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-catalogue/acme-payments-2.3.0-audited.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();
        await OnceProjected(client, "acme-payments", token);

        using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, Karim);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var apis = (await ContractApiTest.Body(response)).GetProperty("apis");
        Assert.Equal(JsonValueKind.Array, apis.ValueKind);
        var acme = Assert.Single(apis.EnumerateArray(), api => api.GetProperty("name").GetString() == "acme-payments");
        Assert.True(acme.TryGetProperty("audit", out var audit), "each API of the catalogue carries the summary of its audit");
        Assert.Equal(JsonValueKind.Object, audit.ValueKind);
        Assert.Equal(
            ["auditedAt", "errors", "failedAt", "warnings"],
            audit.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal((2, 5), (audit.GetProperty("errors").GetInt32(), audit.GetProperty("warnings").GetInt32()));
    }

    /// <summary>Waits until the projection at start of the host lists this API, or the patience of the test runs out.</summary>
    private static async Task OnceProjected(HttpClient client, string name, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, Karim);
            using var response = await client.SendAsync(request, token);
            var listed = response.StatusCode == HttpStatusCode.OK && (await ContractApiTest.Body(response)).TryGetProperty("apis", out var apis)
                ? apis.EnumerateArray().Select(api => api.GetProperty("name").GetString()).ToList()
                : [];
            if (listed.Contains(name))
            {
                return;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team, whose
    /// ruleset is the one of its team space in the test team folders; its clock fixed at the pass of 2026-12-09 at 10:20.
    /// </summary>
    private sealed class CatalogueHost(string url) : FoundryHost
    {
        private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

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
