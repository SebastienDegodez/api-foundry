using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The dated contract / traffic divergences on each card of the catalogue (EP-001-S10, FR-102, NFR-03) against the shared
/// Microcks of the run: the walking skeleton, through the .NET host and its projection at start, which reads the traffic
/// counts a replica of payments-team kept in the shared directory (tests/Resources, the hour of 08:00 UTC, no divergence),
/// and <c>GET /api/portal/catalogue</c> read by checkout-team at 10:00 UTC.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueTrafficDivergencesApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Catalogue = "/api/portal/catalogue";
    private const string Karim = "checkout-team";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-catalogue-divergences-");

    public void Dispose() => shared.Delete(recursive: true);

    // Walking skeleton of S1_Karim voit sur la carte d'une API sans écart un fait daté, jamais un verdict
    [Fact]
    public async Task S1_Walking_skeleton_Karim_sees_on_the_card_of_an_API_without_divergence_a_dated_fact()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0.yaml"));
        var counts = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team", "traffic-counts"));
        File.Copy(SharedInfrastructure.Simulation("reference/api-catalogue/traffic-counts/payments-team/replica-0.json"), Path.Combine(counts.FullName, "replica-0.json"));
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName);
        using var client = host.CreateClient();
        await OnceProjected(client, "acme-payments", token);

        using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, Karim);
        using var response = await client.SendAsync(request, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var acme = Assert.Single((await ContractApiTest.Body(response)).GetProperty("apis").EnumerateArray(), api => api.GetProperty("name").GetString() == "acme-payments");
        Assert.True(acme.TryGetProperty("divergences", out var divergences), "each API of the catalogue carries its contract / traffic divergences");
        Assert.Equal(JsonValueKind.Object, divergences.ValueKind);
        Assert.Equal(
            ["accepted", "ageMinutes", "breaking", "checkedAt", "nonBreaking"],
            divergences.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(
            ((int?)0, (int?)0, (long?)120),
            (Number(divergences, "breaking"), Number(divergences, "nonBreaking"), divergences.GetProperty("ageMinutes").ValueKind == JsonValueKind.Number ? divergences.GetProperty("ageMinutes").GetInt64() : null));
    }

    private static int? Number(JsonElement divergences, string field) =>
        divergences.GetProperty(field).ValueKind == JsonValueKind.Number ? divergences.GetProperty(field).GetInt32() : null;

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
    /// The host reading the shared Microcks anonymously, its shared directory the one holding the counts of the replica of
    /// payments-team; its clock fixed at 2026-12-09 10:00 UTC, two hours after the hour of the counts.
    /// </summary>
    private sealed class CatalogueHost(string url, string directory) : FoundryHost
    {
        private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Pass))));
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = directory,
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
