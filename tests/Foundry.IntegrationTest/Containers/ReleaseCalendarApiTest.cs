using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Forges;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The « Calendrier » panel of the « Changements » page of an API (EP-003-S10, FR-305, NFR-03) against the shared Microcks
/// of the run: the walking skeleton, through the .NET host, its projection at start, which reads acme-payments v2.4.1 in
/// Microcks and the pull request open on acme/payments-contracts in the GitHub simulation (it proposes v3.0.0, which
/// Microcks does not hold), then <c>POST /api/portal/apis/{name}/calendar/service-end</c> by payments-team and
/// <c>GET /api/portal/apis/{name}/calendar</c>. acme-payments v2.4.1 is removed from Microcks at the end, so the other
/// tests of the collection read the catalogue as they left it.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ReleaseCalendarApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Calendar = "/api/portal/apis/acme-payments/calendar";
    private const string Repository = "acme/payments-contracts";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly HttpClient Http = new();

    // Walking skeleton of S1_Inès de payments-team repousse la date de fin de service de la v2.4.1 et le panneau montre la nouvelle date, datée et attribuée
    [Fact]
    public async Task S1_Walking_skeleton_the_owner_team_moves_the_date_until_which_the_old_version_is_served()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-changes/acme-payments-2.4.1.yaml"));
        var importer = $"https://github.com/{Repository}/raw/main/acme-payments.yaml";
        await new MicrocksImporters(microcks).DeclareAsync(importer, "acme-payments", "2.4.1", cancellation: token);
        try
        {
            using var host = new ReleaseCalendarHost(infrastructure);
            using var client = host.CreateClient();
            await OnceComparedAsync(client, token);

            using var fixedResponse = await AnnounceAsync(client, "2027-06-30", token);
            using var movedResponse = await AnnounceAsync(client, "2027-07-31", token);
            var panel = await ContractApiTest.Body(movedResponse);

            Assert.Equal(HttpStatusCode.OK, movedResponse.StatusCode);
            var old = panel.GetProperty("oldVersion");
            Assert.Equal(JsonValueKind.Object, old.ValueKind);
            Assert.Equal("2.4.1", old.GetProperty("version").GetString());
            Assert.Equal("2027-07-31", old.GetProperty("servedUntil").GetString());
            Assert.Equal("payments-team", old.GetProperty("changedBy").GetString());
            Assert.Equal("3.0.0", panel.GetProperty("newVersion").GetProperty("version").GetString());
            Assert.Equal(JsonValueKind.Null, panel.GetProperty("newVersion").GetProperty("availableSince").ValueKind);
        }
        finally
        {
            await RemoveAsync(microcks, importer, "acme-payments", "2.4.1", token);
        }
    }

    private static async Task<HttpResponseMessage> AnnounceAsync(HttpClient client, string until, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Post, Calendar + "/service-end", "payments-team");
        request.Content = JsonContent.Create(new Dictionary<string, string> { ["version"] = "2.4.1", ["servedUntil"] = until });
        return await client.SendAsync(request, token);
    }

    /// <summary>Waits until the projection at start has compared the version proposed, or the patience of the test is over.</summary>
    private static async Task OnceComparedAsync(HttpClient client, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Calendar, "payments-team");
            using var response = await client.SendAsync(request, token);
            if (response.StatusCode == HttpStatusCode.OK
                && (await ContractApiTest.Body(response)).TryGetProperty("oldVersion", out var old) && old.ValueKind == JsonValueKind.Object)
            {
                return;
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
    /// knows, acme/payments-contracts bound to payments-team, its clock fixed on 2027-03-02 at 09:00.
    /// </summary>
    private sealed class ReleaseCalendarHost(SharedInfrastructure infrastructure) : FoundryHost
    {
        private static readonly DateTimeOffset Now = new(2027, 3, 2, 9, 0, 0, TimeSpan.Zero);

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
