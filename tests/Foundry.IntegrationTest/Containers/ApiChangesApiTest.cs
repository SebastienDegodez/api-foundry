using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Forges;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The « Changements » page of an API (EP-003-S02, FR-301, NFR-03) against the shared Microcks of the run: the walking
/// skeleton, through the .NET host, its projection at start, which reads acme-payments v2.4.1 in Microcks and the pull
/// request open on acme/payments-contracts in the GitHub simulation, and <c>GET /api/portal/apis/{name}/changes</c>.
/// acme-payments v2.4.1 is removed from Microcks at the end, so the other tests of the collection read the catalogue as
/// they left it.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ApiChangesApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Changes = "/api/portal/apis/acme-payments/changes";
    private const string Repository = "acme/payments-contracts";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly HttpClient Http = new();

    // Walking skeleton of S1_Karim voit, avant sa fusion, la version proposée d'acme-payments comparée à la version en vigueur, chaque changement classé par opération
    [Fact]
    public async Task S1_Walking_skeleton_the_changes_page_shows_the_version_a_pull_request_proposes_compared_with_the_version_in_force()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-changes/acme-payments-2.4.1.yaml"));
        var importer = $"https://github.com/{Repository}/raw/main/acme-payments.yaml";
        await new MicrocksImporters(microcks).DeclareAsync(importer, "acme-payments", "2.4.1", cancellation: token);
        try
        {
            using var host = new ApiChangesHost(infrastructure);
            using var client = host.CreateClient();

            var (status, comparisons) = await ChangesOnceCompared(client, token);

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(JsonValueKind.Array, comparisons.ValueKind);
            Assert.Equal(
                ["v2.4.1 → v3.0.0"],
                comparisons.EnumerateArray().Select(comparison =>
                    $"v{comparison.GetProperty("currentVersion").GetString()} → v{comparison.GetProperty("proposedVersion").GetString()}"));
        }
        finally
        {
            await RemoveAsync(microcks, importer, "acme-payments", "2.4.1", token);
        }
    }

    /// <summary>The comparisons of the page, once the projection at start has compared a version, or as they are after the patience of the test.</summary>
    private static async Task<(HttpStatusCode Status, JsonElement Comparisons)> ChangesOnceCompared(HttpClient client, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Changes, "payments-team");
            using var response = await client.SendAsync(request, token);
            var comparisons = response.StatusCode == HttpStatusCode.OK && (await ContractApiTest.Body(response)).TryGetProperty("comparisons", out var listed)
                ? listed.Clone()
                : default;
            var compared = comparisons.ValueKind == JsonValueKind.Array && comparisons.GetArrayLength() > 0;
            if (compared || DateTimeOffset.UtcNow > deadline)
            {
                return (response.StatusCode, comparisons);
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>Removes the service and its importer from the shared Microcks (<c>DELETE /api/services/{id}</c>, <c>DELETE /api/jobs/{id}</c>).</summary>
    private static async Task RemoveAsync(Uri microcks, string importer, string service, string version, CancellationToken token)
    {
        using var services = JsonDocument.Parse(await Http.GetStringAsync(new Uri(microcks, "api/services?page=0&size=200"), token));
        foreach (var id in services.RootElement.EnumerateArray()
            .Where(node => node.GetProperty("name").GetString() == service && node.GetProperty("version").GetString() == version)
            .Select(node => node.GetProperty("id").GetString()))
        {
            using var removed = await Http.DeleteAsync(new Uri(microcks, $"api/services/{id}"), token);
        }

        using var jobs = JsonDocument.Parse(await Http.GetStringAsync(new Uri(microcks, "api/jobs?page=0&size=200"), token));
        foreach (var id in jobs.RootElement.EnumerateArray()
            .Where(job => job.GetProperty("repositoryUrl").GetString() == importer)
            .Select(job => job.GetProperty("id").GetString()))
        {
            using var removed = await Http.DeleteAsync(new Uri(microcks, $"api/jobs/{id}"), token);
        }
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously and GitHub through its simulation, as the GitHub App the simulation
    /// knows, acme/payments-contracts bound to payments-team, its clock fixed at the pass of 2026-12-09 at 09:50.
    /// </summary>
    private sealed class ApiChangesHost(SharedInfrastructure infrastructure) : FoundryHost
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 9, 9, 50, 0, TimeSpan.Zero);

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'),
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.github-app.id"] = GitHubSimulation.AppId,
            ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
            ["foundry.github.url"] = GitHubSimulation.Simulation.Url(infrastructure).ToString(),
            ["foundry.github.team-bindings"] = "payments-team=" + Repository,
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Now))));
        }
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
