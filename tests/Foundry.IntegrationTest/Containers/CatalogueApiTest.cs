using Foundry.Infrastructure.Design;
using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.TeamContext;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The catalogue of the portal (EP-001-S01, FR-101, FR-102) against the shared Microcks of the run: the walking skeleton,
/// through the .NET host, its projection at start and <c>GET /api/portal/catalogue</c>; and the projection of the real
/// Microcks, which holds an Events service beside its REST APIs and offers the catalogue its REST APIs only (AC-03).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Catalogue = "/api/portal/catalogue";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly HttpClient Http = new();

    // Walking skeleton of S1_Karim trouve l'API d'une équipe avec son équipe et sa version, datées de son import
    [Fact]
    public async Task S1_Walking_skeleton_the_catalogue_lists_the_API_of_a_team_with_its_team()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(Contract("acme-payments-2.3.0.yaml"));
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync("https://github.com/acme/payments-contracts/raw/main/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var (status, apis) = await CatalogueOnceProjected(client, "acme-payments", token);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(JsonValueKind.Array, apis.ValueKind);
        var acme = apis.EnumerateArray().Where(api => api.GetProperty("name").GetString() == "acme-payments").ToList();
        var listed = Assert.Single(acme);
        Assert.Equal(["payments-team"], listed.GetProperty("owner").GetProperty("teams").EnumerateArray().Select(team => team.GetString()));
        Assert.Equal("2.3.0", listed.GetProperty("version").GetString());
        Assert.Equal("REST", listed.GetProperty("protocol").GetString());
        Assert.Equal("team", listed.GetProperty("owner").GetProperty("kind").GetString());
        Assert.Equal(JsonValueKind.String, listed.GetProperty("importedAt").ValueKind);
        Assert.True(listed.GetProperty("importedAt").TryGetDateTimeOffset(out _), "importedAt reads as a date");
    }

    // AC-03 against the real Microcks: its Events service orders-events 1.2.0 never enters the catalogue of P1.
    [Fact]
    public async Task The_projection_of_the_real_Microcks_lists_its_REST_APIs_and_not_its_Events_service()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        foreach (var file in new[] { "acme-payments-2.3.0.yaml", "geo-referential-1.3.0.yaml", "legacy-invoices-1.0.0.yaml", "orders-events-1.2.0.yaml" })
        {
            infrastructure.Microcks.ImportAsMainArtifact(Contract(file));
        }
        Assert.Contains(("orders-events", "1.2.0", "EVENT"), await ServicesAsync(microcks, token));
        var folder = Directory.CreateTempSubdirectory("foundry-catalogue-");
        var store = new FileCatalogueStore(folder.FullName);
        var microcksContracts = new MicrocksRestContracts(microcks, TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous());
        var ownership = new ApiOwnership(microcksContracts, new TeamRepositoryOwners(new IdentifyRepositoryOwnerUseCase(ConfiguredTeamBindings.Of(null, null))));
        var audits = new AuditImportedContractUseCase(
            new RetrieveImportedContractTextUseCase(microcksContracts),
            new YamlContractOutlines(),
            new TeamRulesets(new TeamAuditRuleChoices(new RetrieveAuditRuleChoicesUseCase(new FileSystemTeamAuditRules(SharedInfrastructure.Simulation("team-spaces"))))));
        var shapes = new YamlContractShapes();
        var noForge = new ForgeRoutes(new Dictionary<Forge, IRepositoryContractsGateway>(), new Dictionary<Forge, IPullRequestForgeGateway>());
        List<string> names;
        try
        {
            new ProjectCatalogueUseCase(ownership, audits, new PullRequestContracts(noForge), new IdentifyContractVersionUseCase(shapes),
                new RetrieveImportedContractUseCase(microcksContracts), new ClassifyCompatibilityUseCase(shapes), new NoTrafficCounted(), store, TimeProvider.System,
                new ProposedApisOfTeamSpaces(new ListProposedApisUseCase(new FileProposedContractStore(folder.FullName), new FileProposedContractStore(folder.FullName))))
                .Handle(new ProjectCatalogueCommand());

            names = [.. new ReadCatalogueUseCase(store, new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System).Handle(new ReadCatalogueQuery(new CatalogueFilter(CatalogueScope.All, null))).Apis.Select(api => api.Api.Name.Value)];
        }
        finally
        {
            folder.Delete(recursive: true);
        }

        Assert.Contains("acme-payments", names);
        Assert.Contains("geo-referential", names);
        Assert.Contains("legacy-invoices", names);
        Assert.DoesNotContain("orders-events", names);
    }

    private static string Contract(string file) => SharedInfrastructure.Simulation("reference/api-catalogue/" + file);

    /// <summary>
    /// The catalogue as the host serves it, once its projection at start has listed this API, or as it is after the
    /// patience of the test.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Apis)> CatalogueOnceProjected(HttpClient client, string api, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, "payments-team");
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

    private static async Task<List<(string Name, string Version, string Type)>> ServicesAsync(Uri microcks, CancellationToken token)
    {
        using var services = JsonDocument.Parse(await Http.GetStringAsync(new Uri(microcks, "api/services?page=0&size=200"), token));
        return [.. services.RootElement.EnumerateArray().Select(service =>
            (service.GetProperty("name").GetString() ?? string.Empty, service.GetProperty("version").GetString() ?? string.Empty, service.GetProperty("type").GetString() ?? string.Empty))];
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

    /// <summary>No traffic counted: this test reads the APIs of the catalogue, not their divergences.</summary>
    private sealed class NoTrafficCounted : ITrafficDivergencesGateway
    {
        public IReadOnlyList<CountedApiDivergences> CountedUntil(DateTimeOffset pass) => [];
    }
}
