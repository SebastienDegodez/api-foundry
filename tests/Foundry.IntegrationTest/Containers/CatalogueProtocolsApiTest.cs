using Foundry.Application.ContractAudits;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.TeamContext;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The Events (AsyncAPI) and GraphQL APIs of the catalogue (EP-001-S16, FR-101, FR-102) against the shared Microcks of the
/// run, loaded with the AsyncAPI contracts orders-events 1.2.0 and stock-events 0.9.0 and the GraphQL schema catalog-graph
/// 3.0.0: the walking skeleton through the .NET host, its projection at start and <c>GET /api/portal/catalogue</c>; and a
/// pass of the projection of the real Microcks, read back under the filter of no protocol. Microcks never fetches a
/// repository URL: the importer jobs are declared, and the one that loses its link reads the reserved host
/// <c>github.invalid</c>, which never resolves, so its next import fails.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CatalogueProtocolsApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Catalogue = "/api/portal/catalogue";

    /// <summary>The GitHub the pass reads: the reserved host <c>github.invalid</c>, which never resolves.</summary>
    private const string GitHub = "http://github.invalid";

    /// <summary>The date of the pass: the verification of the catalogue.</summary>
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    // Walking skeleton of S1_Karim trouve une API Événements avec son équipe, sa version et la date de vérification du catalogue
    [Fact]
    public async Task S1_Walking_skeleton_the_catalogue_lists_an_Events_API_with_its_team_its_version_and_the_date_of_the_pass()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(Contract("orders-events-1.2.0.yaml"));
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync("https://github.com/acme/logistics-contracts/raw/main/orders-events-1.2.0.yaml", "orders-events", "1.2.0", cancellation: token);
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var (status, catalogue) = await CatalogueOnceProjected(client, "orders-events", token);

        Assert.Equal(HttpStatusCode.OK, status);
        var apis = catalogue.TryGetProperty("apis", out var listed) ? listed.EnumerateArray().ToList() : [];
        var orders = Assert.Single(apis, api => api.GetProperty("name").GetString() == "orders-events");
        Assert.Equal("EVENT", orders.GetProperty("protocol").GetString());
        Assert.Equal("team", orders.GetProperty("owner").GetProperty("kind").GetString());
        Assert.Equal(["logistics-team"], orders.GetProperty("owner").GetProperty("teams").EnumerateArray().Select(team => team.GetString()));
        Assert.Equal("1.2.0", orders.GetProperty("version").GetString());
        Assert.Equal(Pass, catalogue.GetProperty("verifiedAt").GetDateTimeOffset());
    }

    // AC-01, AC-02, AC-04 against the real Microcks: its Events and GraphQL services enter the catalogue, owned as REST APIs are.
    [Fact]
    public async Task The_projection_of_the_real_Microcks_lists_its_Events_and_GraphQL_services_with_their_owner_and_version()
    {
        var token = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        foreach (var file in new[] { "orders-events-1.2.0.yaml", "catalog-graph-3.0.0.graphql", "stock-events-0.9.0.yaml" })
        {
            infrastructure.Microcks.ImportAsMainArtifact(Contract(file));
        }
        var importers = new MicrocksImporters(microcks);
        await importers.DeclareAsync(GitHub + "/repos/acme/logistics-contracts/contents/orders-events-1.2.0.yaml", "orders-events", "1.2.0", cancellation: token);
        await importers.DeclareAsync(GitHub + "/repos/acme/shared-contracts/contents/catalog-graph-3.0.0.graphql", "catalog-graph", "3.0.0", cancellation: token);
        var lost = GitHub + "/repos/acme/stock-legacy/contents/stock-events-0.9.0.yaml";
        await importers.DeclareAsync(lost, "stock-events", "0.9.0", cancellation: token);
        await importers.ImportAgainAsync(lost, token);

        var catalogue = (await Projected(microcks));

        Assert.Equal(Pass, catalogue.VerifiedAt);
        Assert.Equal(("EVENT", "logistics-team", "1.2.0"), Card(catalogue, "orders-events"));
        Assert.Equal(("GRAPHQL", "API commune", "3.0.0"), Card(catalogue, "catalog-graph"));
        Assert.Equal(("EVENT", "propriétaire inconnu", "0.9.0"), Card(catalogue, "stock-events"));
    }

    // The adapters the host registers: the AsyncAPI contract the real Microcks holds, compared with a version proposed.
    [Fact]
    public async Task The_AsyncAPI_contract_the_real_Microcks_holds_is_compared_with_a_proposed_version()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(Contract("orders-events-1.2.0.yaml"));
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));

        var held = await host.Services.GetRequiredService<IImportedContracts>().InForceAsync(ApiIdentity.Of("orders-events", "1.2.0"), token);
        var proposed = held.Content.Replace("version: 1.2.0", "version: 2.0.0", StringComparison.Ordinal).Replace("orderId:", "orderNumber:", StringComparison.Ordinal);
        var identified = host.Services.GetRequiredService<IContractVersions>().Identify(proposed);
        var compared = await host.Services.GetRequiredService<IContractCompatibility>().ClassifyAsync(held.Content, proposed, token);

        Assert.Equal(("orders-events", "2.0.0", true), (identified?.Name, identified?.Version, identified?.OfEvents));
        Assert.Equal("breaking", compared.Compatibility);
        Assert.Equal(
            [("SEND orders/created", "orderId", "removed", "breaking"), ("SEND orders/created", "orderNumber", "added", "compatible")],
            compared.Changes.Select(change => (change.Operation, change.Location[^1], change.Sign, change.Verdict)));
        Assert.Empty(compared.NotCompared);
    }

    // The adapters the host registers: the schema the real Microcks holds, compared with the same version proposed otherwise.
    [Fact]
    public async Task The_GraphQL_schema_the_real_Microcks_holds_is_compared_with_the_one_proposed()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(Contract("films-graph-1.0.0.graphql"));
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));

        var held = await host.Services.GetRequiredService<IImportedContracts>().InForceAsync(ApiIdentity.Of("films-graph", "1.0.0"), token);
        var proposed = held.Content.Replace("stars: Int!", "score: Int!", StringComparison.Ordinal);
        var identified = host.Services.GetRequiredService<IContractVersions>().Identify(proposed);
        var compared = await host.Services.GetRequiredService<IContractCompatibility>().ClassifyAsync(held.Content, proposed, token);

        Assert.Equal(("films-graph", "1.0.0", true, false), (identified?.Name, identified?.Version, identified?.OfGraphQl, identified?.OfEvents));
        Assert.Equal("breaking", compared.Compatibility);
        Assert.Equal(
            [
                ("TYPE Review", "output", "score", "added", "compatible"), ("TYPE Review", "output", "stars", "removed", "breaking"),
                ("TYPE ReviewInput", "input", "score", "added", "breaking"), ("TYPE ReviewInput", "input", "stars", "removed", "breaking"),
            ],
            compared.Changes.Select(change => (change.Operation, change.Part, change.Location[^1], change.Sign, change.Verdict)).Order());
        Assert.Equal([("TYPE Review", "MUTATION addReview, SUBSCRIPTION reviewAdded"), ("TYPE ReviewInput", "MUTATION addReview")],
            compared.Reached.Select(type => (type.Type, string.Join(", ", type.Operations))).Order());
    }

    // The adapters the host registers: the .proto files the real Microcks holds, with the file a pull request changes, then the next version it adds.
    [Fact]
    public async Task The_proto_files_the_real_Microcks_holds_are_compared_with_those_of_a_pull_request()
    {
        const string Service = "acme.payments.v1.RefundService";
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(Contract("refund-service-v1.proto"));
        using var host = new CatalogueHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        var versions = host.Services.GetRequiredService<IContractVersions>();
        var held = await host.Services.GetRequiredService<IImportedContracts>().InForceAsync(ApiIdentity.Of(Service, "v1"), token);
        async Task<IEnumerable<(string, string, string, string)>> ChangesAsync(string service, string proto)
        {
            IReadOnlyList<PullRequestContract> files = [new("protos/refund.proto", proto)];
            Assert.Equal([service], versions.GrpcServices(files));
            var proposed = versions.GrpcProposal(new ProposedGrpcFiles(held.Content, service, files))!;
            Assert.Equal((service, true), (versions.Identify(proposed)?.Name, versions.Identify(proposed)?.OfGrpc));
            var compared = await host.Services.GetRequiredService<IContractCompatibility>().ClassifyAsync(held.Content, proposed, token);
            return compared.Changes.Select(change => (change.Operation, change.Location[^1], change.Kind, change.Verdict));
        }

        var file = await File.ReadAllTextAsync(Contract("refund-service-v1.proto"), token);
        Assert.Empty(await ChangesAsync(Service, file));
        Assert.Equal([("MESSAGE RefundRequest", "amount", "renumbered", "breaking")], await ChangesAsync(Service, file.Replace("Money amount = 2;", "Money amount = 9;", StringComparison.Ordinal)));
        Assert.Equal(
            [("MESSAGE RefundRequest", "note", "renamed", "risky")],
            await ChangesAsync("acme.payments.v2.RefundService", file.Replace("payments.v1", "payments.v2", StringComparison.Ordinal).Replace("string note", "string memo", StringComparison.Ordinal)));
    }

    private static string Contract(string file) => SharedInfrastructure.Simulation("reference/api-catalogue/" + file);

    /// <summary>
    /// A pass of the projection of the real Microcks at the date of the pass, the repositories of orders-events and
    /// stock-events bound to their teams, then the catalogue read under the filter of every API and every protocol.
    /// </summary>
    private static async Task<CatalogueViewModel> Projected(Uri microcks)
    {
        var folder = Directory.CreateTempSubdirectory("foundry-catalogue-");
        try
        {
            var store = new FileCatalogueStore(folder.FullName);
            var clock = new FixedTime(Pass);
            var contracts = new MicrocksRestContracts(
                microcks, TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous(), new ImporterRepositories(new Uri(GitHub), new Uri("https://dev.azure.com")), new ConsoleImporterLog());
            var ownership = new OwnedApis(contracts, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(SettingsAlone.Of("logistics-team=acme/logistics-contracts,warehouse-team=acme/stock-legacy", null))), new OpenApiContractReader());
            var audits = new ImportedContractAudits(
                new DesignImportedContractTexts(new ImportedContractTextsOfDesign(contracts)),
                new YamlContractOutlines(),
                new TeamAuditRuleChoices(
                    new TeamSpaceAuditRules(new FileSystemTeamAuditRules(SharedInfrastructure.Simulation("team-spaces")))));
            var shapes = new YamlContractShapes();
            var noForge = new ForgeRoutes(new Dictionary<Forge, IRepositoryContractsGateway>(), new Dictionary<Forge, IPullRequestForgeGateway>());
            await new ProjectCatalogueUseCase(
                new DesignServedApiOwnerships(new OwnedApisOfDesign(ownership)),
                new ProposedVersionSourcesReader(
                    noForge,
                    new ContractGovernanceVersions(new ContractIdentities(shapes)),
                    new TestDesignImportedContracts(new ImportedContractTextsOfDesign(contracts)),
                    new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                    new ContractGovernanceAudits(audits),
                    new NoTrafficCounted()),
                store, clock, new NoProposedApis())
                .HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
            return (await new ReadCatalogueUseCase(store, new NoKeptOperations(), new StalenessThreshold(TimeSpan.FromDays(7)), clock, Foundry.IntegrationTest.Catalogue.Users.Anonymous())
                .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>The protocol, owner and version of the API of this name the catalogue lists; none when it lists none.</summary>
    private static (string Protocol, string Owner, string Version)? Card(CatalogueViewModel catalogue, string name) =>
        catalogue.Apis.FirstOrDefault(api => api.Api.Name.Value == name) is { } api
            ? (api.Protocol, Owner(api.Owner), api.Api.Version.Value)
            : null;

    private static string Owner(ApiOwner owner) =>
        owner.IsUnknown() ? "propriétaire inconnu" : owner.IsCommon() ? "API commune" : string.Join(',', owner.Teams.Select(team => team.Value));

    /// <summary>
    /// The catalogue as the host serves it, once its projection at start has listed this API, or as it is after the
    /// patience of the test.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Catalogue)> CatalogueOnceProjected(HttpClient client, string api, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, Catalogue, "logistics-team");
            using var response = await client.SendAsync(request, token);
            var catalogue = response.StatusCode == HttpStatusCode.OK ? (await ContractApiTest.Body(response)).Clone() : default;
            var projected = catalogue.ValueKind == JsonValueKind.Object && catalogue.TryGetProperty("apis", out var apis)
                && apis.EnumerateArray().Any(entry => entry.GetProperty("name").GetString() == api);
            if (projected || DateTimeOffset.UtcNow > deadline)
            {
                return (response.StatusCode, catalogue);
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of orders-events bound to logistics-team, its clock
    /// fixed at the date of the pass.
    /// </summary>
    private sealed class CatalogueHost(string url) : FoundryHost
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
            ["foundry.github.team-bindings"] = "logistics-team=acme/logistics-contracts",
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>No traffic counted: this test reads the protocols of the catalogue, not their divergences.</summary>
    private sealed class NoTrafficCounted : ITrafficDivergencesGateway
    {
        public ValueTask<IReadOnlyList<CountedApiDivergences>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<CountedApiDivergences>>([]);
    }

    /// <summary>No contract proposed from traffic: the catalogue lists the APIs of Microcks only.</summary>
    private sealed class NoProposedApis : IProposedApisGateway
    {
        public ValueTask<IReadOnlyList<ProposedApiRecord>> ProposedAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ProposedApiRecord>>([]);
    }
}
