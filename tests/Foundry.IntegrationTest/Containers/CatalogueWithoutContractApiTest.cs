using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The APIs without contract of the catalogue (EP-001-S15, FR-107) against the shared Microcks of the run: the walking
/// skeleton, through the .NET host, its projection at start, which reads the proposed contract loyalty-team keeps in the
/// shared directory as the store of the decisions wrote it, and <c>GET /api/portal/catalogue</c>.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueWithoutContractApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Catalogue = "/api/portal/catalogue";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly string decisions = Directory.CreateTempSubdirectory("foundry-decisions-").FullName;

    public void Dispose() => Directory.Delete(decisions, recursive: true);

    // Walking skeleton of S1_Karim voit loyalty-points sans contrat, avec son contrat proposé en revue depuis le 2026-12-04
    [Fact]
    public async Task S1_Walking_skeleton_the_catalogue_lists_loyalty_points_without_contract_with_its_proposed_contract_in_review()
    {
        var token = TestContext.Current.CancellationToken;
        Keep("loyalty-team");
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), decisions);
        using var client = host.CreateClient();

        var (status, apis) = await CatalogueOnceProjected(client, "loyalty-points", token);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(JsonValueKind.Array, apis.ValueKind);
        var loyalty = Assert.Single(apis.EnumerateArray(), api => api.GetProperty("name").GetString() == "loyalty-points");
        Assert.Equal(["loyalty-team"], loyalty.GetProperty("owner").GetProperty("teams").EnumerateArray().Select(team => team.GetString()));
        Assert.True(loyalty.TryGetProperty("proposedContract", out var proposed), "an API without contract carries its proposed contract");
        Assert.Equal("inReview", proposed.GetProperty("state").GetString());
        Assert.Equal(new DateTime(2026, 12, 4), proposed.GetProperty("at").GetDateTimeOffset().UtcDateTime.Date);
    }

    /// <summary>The proposed contracts this team space keeps in tests/Resources, copied into the shared directory of the host.</summary>
    private void Keep(string team)
    {
        var from = SharedInfrastructure.Simulation(Path.Combine("reference", "catalogue-without-contract", team, "proposed-contracts"));
        var to = Directory.CreateDirectory(Path.Combine(decisions, team, "proposed-contracts")).FullName;
        foreach (var document in Directory.EnumerateFiles(from, "*.json"))
        {
            File.Copy(document, Path.Combine(to, Path.GetFileName(document)));
        }
    }

    /// <summary>The catalogue as the host serves it, once its projection at start lists this API, or as it is after the patience of the test.</summary>
    private static async Task<(HttpStatusCode Status, JsonElement Apis)> CatalogueOnceProjected(HttpClient client, string api, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, "checkout-team");
            using var response = await client.SendAsync(request, token);
            var apis = response.StatusCode == HttpStatusCode.OK && (await ContractApiTest.Body(response)).TryGetProperty("apis", out var listed)
                ? listed.Clone()
                : default;
            var projected = apis.ValueKind == JsonValueKind.Array && apis.EnumerateArray().Any(entry => entry.GetProperty("name").GetString() == api);
            if (projected || DateTimeOffset.UtcNow > deadline)
            {
                return (response.StatusCode, apis);
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>The host reading the shared Microcks anonymously and the decisions of the test, its clock fixed after the proposal.</summary>
    private sealed class CatalogueHost(string url, string decisions) : FoundryHost
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Now))));
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = decisions,
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
