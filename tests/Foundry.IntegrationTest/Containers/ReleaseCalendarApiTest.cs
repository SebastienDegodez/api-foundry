using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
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
/// <c>GET /api/portal/apis/{name}/calendar</c>. Then the merge of that pull request and the import of v3.0.0 into the
/// same Microcks: a second pass sees it there and the panel dates its availability by that pass. acme-payments v2.4.1 and
/// v3.0.0 are removed from Microcks at the end, so the other tests of the collection read the catalogue as they left it.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ReleaseCalendarApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Calendar = "/api/portal/apis/acme-payments/calendar";
    private const string Repository = "acme/payments-contracts";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly HttpClient Http = new();
    private static readonly DateTimeOffset Announced = new(2027, 3, 2, 9, 0, 0, TimeSpan.Zero);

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
            using var host = new ReleaseCalendarHost(infrastructure, new PassClock(Announced), new MergeablePullRequest());
            using var client = host.CreateClient();
            await OnceComparedAsync(client, token);

            await SpaceAdministrators.NameAsync(client, "payments-team");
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

    // S3_Karim voit la v3.0.0 disponible sur le mock depuis le jour où le portail l'a constatée dans Microcks
    [Fact]
    public async Task S3_the_new_version_imported_into_Microcks_is_available_on_the_mock_since_the_pass_that_saw_it_there()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-changes/acme-payments-2.4.1.yaml"));
        var importer = $"https://github.com/{Repository}/raw/main/acme-payments.yaml";
        await new MicrocksImporters(microcks).DeclareAsync(importer, "acme-payments", "2.4.1", cancellation: token);
        var clock = new PassClock(new DateTimeOffset(2027, 1, 10, 9, 20, 0, TimeSpan.Zero));
        var pullRequest = new MergeablePullRequest();
        try
        {
            // The passes are the test's alone: the one of the start, still counting, would write its catalogue over the second.
            using var host = new ReleaseCalendarHost(infrastructure, clock, pullRequest, projectionInterval: "PT0S");
            using var client = host.CreateClient();
            await host.Services.GetRequiredService<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);

            pullRequest.Merge(new DateTimeOffset(2027, 1, 12, 10, 30, 0, TimeSpan.Zero));
            // Under the name of its contract, the one artefact of acme-payments v3.0.0 in the shared Microcks: Microcks keeps
            // one main artifact per name, so it stands beside no other of the same version.
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-changes/acme-payments-3.0.0.yaml"), "acme-payments-3.0.0.yaml");
            var seen = new DateTimeOffset(2027, 1, 12, 10, 50, 0, TimeSpan.Zero);
            clock.Now = seen;
            await host.Services.GetRequiredService<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);

            using var request = ContractApiTest.Request(HttpMethod.Get, Calendar, "checkout-team");
            using var response = await client.SendAsync(request, token);
            var panel = await ContractApiTest.Body(response);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var proposed = panel.GetProperty("newVersion");
            Assert.Equal("3.0.0", proposed.GetProperty("version").GetString());
            Assert.Equal(JsonValueKind.String, proposed.GetProperty("availableSince").ValueKind);
            Assert.Equal(seen, proposed.GetProperty("availableSince").GetDateTimeOffset());
            Assert.Equal(seen, panel.GetProperty("verifiedAt").GetDateTimeOffset());
            Assert.Equal("2.4.1", panel.GetProperty("oldVersion").GetProperty("version").GetString());
        }
        finally
        {
            await RemoveAsync(microcks, importer, "acme-payments", "2.4.1", token);
            await RemoveAsync(microcks, importer, "acme-payments", "3.0.0", token);
        }
    }

    private static async Task<HttpResponseMessage> AnnounceAsync(HttpClient client, string until, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Post, Calendar + "/service-end", "payments-team");
        request.Content = JsonContent.Create(new Dictionary<string, string> { ["version"] = "2.4.1", ["servedUntil"] = until });
        return await client.SendAsync(request, token);
    }

    /// <summary>Waits until the projection at start has compared the version proposed; fails once the patience of the test is over.</summary>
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

        Assert.Fail($"The projection at start compared no version of acme-payments within {Patience.TotalSeconds} seconds");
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
    /// knows, acme/payments-contracts bound to payments-team, its clock the one of the test, the pull request n°42 merged
    /// once the test merges it.
    /// </summary>
    private sealed class ReleaseCalendarHost(SharedInfrastructure infrastructure, PassClock clock, MergeablePullRequest pullRequest, string projectionInterval = "PT10M") : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["acme-payments"] = "payments-team" };

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'),
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.github-app.id"] = GitHubSimulation.AppId,
            ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
            ["foundry.github.url"] = GitHubSimulation.Simulation.Url(infrastructure).ToString(),
            ["foundry.github.team-bindings"] = "payments-team=" + Repository,
            [CatalogueModule.ProjectionInterval] = projectionInterval,
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                var forge = services.Single(service => service.ServiceType == typeof(IRepositoryPullRequestsGateway));
                services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
                services.Replace(ServiceDescriptor.Singleton<IRepositoryPullRequestsGateway>(provider =>
                    pullRequest.Over((IRepositoryPullRequestsGateway)forge.ImplementationFactory!(provider))));
            });
        }
    }

    /// <summary>The clock of the passes, moved by the test.</summary>
    private sealed class PassClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>
    /// The pull request n°42 of acme/payments-contracts, open as the GitHub simulation lists it until the test merges it: then
    /// no longer listed open, and merged at the instant the test gives. Every other read is the simulation's.
    /// </summary>
    private sealed class MergeablePullRequest
    {
        private const int Number = 42;
        private PullRequestOutcome? merged;

        public void Merge(DateTimeOffset at) => Volatile.Write(ref merged, new PullRequestOutcome(PullRequestState.Merged, at));

        public IRepositoryPullRequestsGateway Over(IRepositoryPullRequestsGateway forge) => new Reads(this, forge);

        private sealed class Reads(MergeablePullRequest pullRequest, IRepositoryPullRequestsGateway forge) : IRepositoryPullRequestsGateway
        {
            public async ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken)
            {
                var open = await forge.OpenOnAsync(repository, cancellationToken);
                return Volatile.Read(ref pullRequest.merged) is null ? open : [.. open.Where(listed => listed.Number != Number)];
            }

            public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest open, CancellationToken cancellationToken) =>
                forge.ContractsOfAsync(repository, open, cancellationToken);

            public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
                number == Number && Volatile.Read(ref pullRequest.merged) is { } outcome ? ValueTask.FromResult<PullRequestOutcome?>(outcome) : forge.OutcomeOfAsync(repository, number, cancellationToken);
        }
    }
}
