using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Forges;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The replay of a proposed version (EP-003-S03, FR-302) against the shared Microcks of the run: the walking skeleton,
/// through the .NET host and its projection at start. Microcks imported acme-payments v2.4.1 with « remboursement-01 » and
/// « consultation-01 », which the delivered examples journal of payments-team holds, reviewed by Inès and merged, and which
/// a team's CI replayed with success; the pull request n°42 of the GitHub simulation proposes v3.0.0. One pass compares it,
/// keeps both examples verified, reads them in Microcks and hands the replay pull request to the forge, simulated here by a
/// recording of what it is handed (AC-01, AC-03); <c>GET /api/portal/apis/{name}/changes</c> serves the replay, not imported.
/// Foundry reaches Microcks through a relay that records each of its requests: every one is a read (<c>GET</c>), never a
/// write nor the launch of a test, and Microcks then holds no example of v3.0.0 and no test more (AC-03). Its service
/// account is anonymous here: the token, when there is one, is asked of the identity provider, never of Microcks.
/// acme-payments v2.4.1 is removed from Microcks at the end, so the other tests of the collection read the catalogue as they
/// left it.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class VersionReplayApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Changes = "/api/portal/apis/acme-payments/changes";
    private const string Repository = "acme/payments-contracts";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly HttpClient Http = new();

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-version-replay-");

    public void Dispose() => shared.Delete(recursive: true);

    // Walking skeleton of S1_Inès reçoit la PR de rejeu de la v3.0.0 avec les 61 exemples vérifiés de la v2.4.1
    [Fact]
    public async Task S1_Walking_skeleton_the_changes_page_shows_the_replay_pull_request_of_the_proposed_version_with_the_verified_examples()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/version-replay/acme-payments-2.4.1.yaml"));
        var importer = $"https://github.com/{Repository}/raw/main/acme-payments.yaml";
        await new MicrocksImporters(microcks).DeclareAsync(importer, "acme-payments", "2.4.1", cancellation: token);
        var tests = new MicrocksLaunchedTests(microcks);
        await tests.LaunchAsync("acme-payments:2.4.1", MicrocksLaunchedTests.ItsOwnMocks + "acme-payments/2.4.1", ["POST /refunds", "GET /refunds/{refundId}"], token);
        var service = await tests.ServiceIdAsync("acme-payments", "2.4.1", token);
        var launchedBefore = await tests.CountAsync(service, token);
        var team = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team"));
        File.Copy(SharedInfrastructure.Simulation("reference/version-replay/payments-team/delivered-examples.jsonl"),
            Path.Combine(team.FullName, "delivered-examples.jsonl"));
        var forge = new RecordedReplays();
        using var relay = new MicrocksRelay(microcks);
        try
        {
            using var host = new VersionReplayHost(relay.Address, infrastructure, shared.FullName, forge);
            using var client = host.CreateClient();

            var (status, replay) = await ReplayOnceOpened(client, token);

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(JsonValueKind.Object, replay.ValueKind);
            Assert.Equal(["examples", "importedAt", "openedAt", "testedAt", "url", "withdrawn"], replay.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
            Assert.Equal(2, replay.GetProperty("examples").GetInt32());
            Assert.Equal(JsonValueKind.Null, replay.GetProperty("importedAt").ValueKind);
            var delivery = Assert.Single(forge.Deliveries);
            Assert.Equal("3.0.0", delivery.Replayed.Version.Value);
            Assert.Equal(["ex-consultation-01", "ex-remboursement-01"], delivery.Examples.Written.Select(example => example.Example).Order(StringComparer.Ordinal));
            // Walking skeleton of S1_Inès reçoit dans la PR de rejeu de la v3.0.0 un échantillon de trafic par classe d'équivalence
            // de refunds.create, 5 au plus (EP-003-S04): no traffic of test reached this replica, so refunds.create, touched,
            // is sampled with no sample and no call, dated by the pass, counts only.
            var samples = await SamplesOfRefundsAsync(client, token);
            Assert.Equal(JsonValueKind.Object, samples.ValueKind);
            Assert.Equal(["calls", "sampledAt", "samples"], samples.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
            Assert.Equal(0, samples.GetProperty("samples").GetInt32());
            Assert.Equal("2026-12-10T09:15:00+00:00", samples.GetProperty("sampledAt").GetString());
            Assert.Empty(delivery.Examples.Samples);
            Assert.NotEmpty(relay.Requests);
            Assert.All(relay.Requests, request => Assert.StartsWith("GET ", request, StringComparison.Ordinal));
            Assert.Equal(HttpStatusCode.NotFound, await StatusOfAsync(microcks, "api/services/acme-payments:3.0.0", token));
            Assert.Equal(launchedBefore, await tests.CountAsync(service, token));
        }
        finally
        {
            await RemoveAsync(microcks, importer, "acme-payments", "2.4.1", token);
        }
    }

    // Walking skeleton of S1_Inès voit dans la colonne « Impact rejoué » ce que le test « rejeu-2.4.1 » a trouvé pour refunds.create, daté du test :
    // l'exemple qu'il a rejoué, aucun en échec ; un test lancé après lui sans nom, ou d'un autre nom, n'est pas lu
    [Fact]
    public async Task S1_Walking_skeleton_the_changes_page_shows_what_the_replay_test_the_team_launched_in_Microcks_found()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/version-replay/acme-payments-2.4.1.yaml"));
        var importer = $"https://github.com/{Repository}/raw/main/acme-payments.yaml";
        await new MicrocksImporters(microcks).DeclareAsync(importer, "acme-payments", "2.4.1", cancellation: token);
        var tests = new MicrocksLaunchedTests(microcks);
        await tests.LaunchAsync("acme-payments:2.4.1", MicrocksLaunchedTests.ItsOwnMocks + "acme-payments/2.4.1", ["POST /refunds", "GET /refunds/{refundId}"], token);
        var team = Directory.CreateDirectory(Path.Combine(shared.FullName, "payments-team"));
        File.Copy(SharedInfrastructure.Simulation("reference/version-replay/payments-team/delivered-examples.jsonl"),
            Path.Combine(team.FullName, "delivered-examples.jsonl"));
        using var relay = new MicrocksRelay(microcks);
        try
        {
            using var host = new VersionReplayHost(relay.Address, infrastructure, shared.FullName, new RecordedReplays(), "PT1S");
            using var client = host.CreateClient();
            Assert.Equal(JsonValueKind.Object, (await ReplayOnceOpened(client, token)).Replay.ValueKind);

            // The replay pull request merged, the importer of Microcks imports v3.0.0 with its examples; the team's CI then
            // launches the test « rejeu-2.4.1 » against the mock of v3.0.0. Foundry launches nothing.
            infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/version-replay/acme-payments-3.0.0-replayed.yaml"));
            var launchedAt = await tests.LaunchAsync("acme-payments:3.0.0", MicrocksLaunchedTests.ItsOwnMocks + "acme-payments/3.0.0",
                ["POST /refunds", "GET /refunds/{refundId}"], "rejeu-2.4.1", token);
            await tests.LaunchAsync("acme-payments:3.0.0", MicrocksLaunchedTests.ItsOwnMocks + "acme-payments/3.0.0", ["POST /refunds"], token);
            await tests.LaunchAsync("acme-payments:3.0.0", MicrocksLaunchedTests.ItsOwnMocks + "acme-payments/3.0.0", ["POST /refunds"], "rejeu-9.9.9", token);
            var replayed = await tests.ServiceIdAsync("acme-payments", "3.0.0", token);

            await ReplayOnceTested(client, token);
            await Task.Delay(TimeSpan.FromSeconds(3), token);
            var (status, replay) = await ReplayOnceOpened(client, token);

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(JsonValueKind.String, replay.GetProperty("testedAt").ValueKind);
            Assert.Equal(launchedAt, replay.GetProperty("testedAt").GetDateTimeOffset());
            var impact = (await OperationOfRefundsAsync(client, token)).GetProperty("replayed");
            Assert.Equal(["examples", "failedExamples", "refusedCalls", "refusedSamples", "samples"], impact.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
            Assert.Equal(1, impact.GetProperty("examples").GetInt32());
            Assert.Equal(0, impact.GetProperty("failedExamples").GetInt32());
            Assert.All(relay.Requests, request => Assert.StartsWith("GET ", request, StringComparison.Ordinal));
            Assert.Equal(3, await tests.CountAsync(replayed, token));
        }
        finally
        {
            await RemoveAsync(microcks, importer, "acme-payments", "2.4.1", token);
            await RemoveAsync(microcks, importer, "acme-payments", "3.0.0", token);
        }
    }

    /// <summary>The replay of the one comparison of the page once a pass read its test, or as the page last served it when the patience of the test runs out.</summary>
    private static async Task<(HttpStatusCode Status, JsonElement Replay)> ReplayOnceTested(HttpClient client, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + (4 * Patience);
        while (true)
        {
            var (status, replay) = await ReplayOnceOpened(client, token);
            if ((replay.ValueKind == JsonValueKind.Object && replay.TryGetProperty("testedAt", out var tested) && tested.ValueKind == JsonValueKind.String)
                || DateTimeOffset.UtcNow > deadline)
            {
                return (status, replay);
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>refunds.create, <c>POST /refunds</c>, as the page shows it in its one comparison.</summary>
    private static async Task<JsonElement> OperationOfRefundsAsync(HttpClient client, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, Changes, "payments-team");
        using var response = await client.SendAsync(request, token);
        return (await ContractApiTest.Body(response)).GetProperty("comparisons")[0].GetProperty("operations").EnumerateArray()
            .Single(operation => operation.GetProperty("key").GetString() == "POST /refunds").Clone();
    }

    /// <summary>The replay of the one comparison of the page once a pass opened it, or as the page last served it when the patience of the test runs out.</summary>
    private static async Task<(HttpStatusCode Status, JsonElement Replay)> ReplayOnceOpened(HttpClient client, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Changes, "payments-team");
            using var response = await client.SendAsync(request, token);
            var replay = response.StatusCode == HttpStatusCode.OK
                && (await ContractApiTest.Body(response)).TryGetProperty("comparisons", out var comparisons)
                && comparisons.ValueKind == JsonValueKind.Array && comparisons.GetArrayLength() > 0
                && comparisons[0].TryGetProperty("replay", out var found)
                ? found.Clone()
                : default;
            if (replay.ValueKind == JsonValueKind.Object || DateTimeOffset.UtcNow > deadline)
            {
                return (response.StatusCode, replay);
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>The traffic samples the page shows for refunds.create, <c>POST /refunds</c>, in its one comparison.</summary>
    private static async Task<JsonElement> SamplesOfRefundsAsync(HttpClient client, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, Changes, "payments-team");
        using var response = await client.SendAsync(request, token);
        return (await ContractApiTest.Body(response)).GetProperty("comparisons")[0].GetProperty("operations").EnumerateArray()
            .Single(operation => operation.GetProperty("key").GetString() == "POST /refunds").GetProperty("samples").Clone();
    }

    private static async Task<HttpStatusCode> StatusOfAsync(Uri microcks, string path, CancellationToken token)
    {
        using var response = await Http.GetAsync(new Uri(microcks, path), token);
        return response.StatusCode;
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

    /// <summary>The forge, simulated: each replay pull request it is handed is recorded, and answered at an address of its own.</summary>
    private sealed class RecordedReplays : IReplayPullRequestsGateway
    {
        private readonly List<ReplayDelivery> deliveries = [];

        public IReadOnlyList<ReplayDelivery> Deliveries
        {
            get
            {
                lock (deliveries)
                {
                    return [.. deliveries];
                }
            }
        }

        public ValueTask<Uri> OpenAsync(ReplayDelivery delivery, CancellationToken cancellationToken)
        {
            lock (deliveries)
            {
                deliveries.Add(delivery);
                return ValueTask.FromResult(new Uri($"https://github.com/{Repository}/pull/{100 + deliveries.Count}"));
            }
        }

        public ValueTask<Uri?> UpdateAsync(ReplayDelivery delivery, CancellationToken cancellationToken) =>
            throw new NotSupportedException("The pull request n°42 proposes v3.0.0 once.");
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously through the relay, and GitHub through its simulation, acme/payments-contracts bound to
    /// payments-team, its shared folder the one holding the journal of payments-team, the replay pull requests recorded; its
    /// clock fixed at the pass of 2026-12-10 at 09:15.
    /// </summary>
    private sealed class VersionReplayHost(Uri microcks, SharedInfrastructure infrastructure, string directory, RecordedReplays forge, string? interval = null) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["acme-payments"] = "payments-team" };

        private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 15, 0, TimeSpan.Zero);

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks.ToString().TrimEnd('/'),
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.github-app.id"] = GitHubSimulation.AppId,
            ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
            ["foundry.github.url"] = GitHubSimulation.Simulation.Url(infrastructure).ToString(),
            ["foundry.github.team-bindings"] = "payments-team=" + Repository,
            ["foundry.decisions.directory"] = directory,
            ["foundry.catalogue.projection-interval"] = interval ?? "PT10M",
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services
                .Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Now)))
                .Replace(ServiceDescriptor.Singleton<IReplayPullRequestsGateway>(forge)));
        }
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
