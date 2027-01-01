using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Design;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.ApiDeletions;
using Foundry.UnitTest.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Reqnroll;

// Bindings of private-api-traffic.feature: what the traffic a team imports tells of an API private to another one (A5.3, NFR-A02), at the
// use-case level, over the ports the modules of the host compose (CatalogueOfTheModules): the real HAR reader, ownership, catalogue,
// journals of the visibility and of the assignments. Microcks and the repository of orders-team are doubles.
namespace Foundry.UnitTest.Visibility;

[Binding]
[Scope(Tag = "private-api-traffic")]
public sealed class PrivateApiTrafficSteps : IDisposable
{
    private const string Bindings = "payments-team=acme/payments-api,orders-team=acme/orders-api";

    /// <summary>The host of an API of orders-team, which every HAR file calls unless told otherwise: its calls are kept.</summary>
    private const string SharedHost = "api.acme.example";

    private const string PrivateHost = "scores.acme.example";

    private readonly RepositoryOfOrders repository = new();
    private readonly List<HarImportReport> reports = [];
    private readonly List<Exception?> refusals = [];
    private CatalogueOfTheModules? host;
    private SignedInUser person = SignedInUser.MemberOf();
    private IReadOnlyList<(string Api, string Told)> listed = [];
    private ProposedExamples? proposed;
    private MicrocksTestProposalViewModel? test;
    private ObservedExchange? exported;
    private PublishedConsolidatedContract? consolidated;
    private (ApiIdentity Api, string Type, string Label) labelled;
    private PathPatternListViewModel? patterns;

    private CatalogueOfTheModules Host => host!;

    private TeamSpaceId Space => person.TeamSpaces()[0];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => host?.Dispose();

    [Given("^personne n'est connecté$")]
    public Task NobodySignedIn() => SignedInAsync();

    [Given(@"^(?:Karim|Inès), membre de (\S+)$")]
    public Task MemberOf(string teamSpace) => SignedInAsync(teamSpace);

    [Given(@"^Karim, membre de (\S+) et de (\S+)$")]
    public Task MemberOfTwo(string teamSpace, string other) => SignedInAsync(teamSpace, other);

    /// <summary>The person of these team spaces, who acts in the first.</summary>
    private async Task SignedInAsync(params string[] teamSpaces)
    {
        person = SignedInUser.MemberOf(teamSpaces);
        host = new CatalogueOfTheModules(person, Bindings, services =>
        {
            services.AddSingleton<ITeamSpaceContracts>(repository);
            services.AddSingleton<IRepositoryContractFilesGateway>(repository);
            services.AddSingleton<IRepositoryContractsGateway>(repository);
            services.AddSingleton<IContractAuditLog>(new NoAuditLog());
            services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        });
        foreach (var teamSpace in new[] { "payments-team", "orders-team" })
        {
            var settings = Directory.CreateDirectory(Path.Combine(Host.TeamSpaces, teamSpace, ".foundry"));
            await File.WriteAllTextAsync(Path.Combine(settings.FullName, "config.yaml"), "seed: 5\n", Token);
        }

        Host.HoldsRest("Orders API", "1.0.0", "acme/orders-api", Contract(ApiIdentity.Of("Orders API", "1.0.0"), SharedHost, "/orders"));
    }

    [Given(@"^« ([^»]+) » (\S+), (privée|interne), est de payments-team (par son dépôt|par affectation d'un administrateur)$")]
    public async Task ApiOfPayments(string api, string version, string visibility, string attachment)
    {
        var assigned = attachment != "par son dépôt";
        Host.HoldsRest(api, version, assigned ? "acme/shared-apis" : "acme/payments-api", Contract(ApiIdentity.Of(api, version), PrivateHost, "/scores"));
        await Host.ReadsMicrocksAsync(1);
        if (assigned)
        {
            await AssignToPaymentsAsync(api);
        }

        if (visibility == "privée")
        {
            await MakePrivateAsync(api);
        }

        await Host.ReadsMicrocksAsync(1);
    }

    private async Task AssignToPaymentsAsync(string api)
    {
        using var scope = Host.Provider.CreateScope();
        await new AssignApiUseCase(Host.Port<IAssignmentJournalGateway>(), Host.Port<IAssignmentSources>(), Host.Clock, SignedInUser.Administrator(),
                scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>())
            .HandleAsync(new AssignApiCommand(new ApiAssignmentDecisionId(Guid.NewGuid()), api, "payments-team", new PartnersRead([]), "Nadia"), Token);
    }

    private Task MakePrivateAsync(string api) =>
        new ChooseApiVisibilityUseCase(Host.Port<IKeptCatalogueGateway>(), Host.Port<IApiVisibilityJournalGateway>(), Host.Clock, SignedInUser.ManagerOf("payments-team"))
            .HandleAsync(new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(api), ApiVisibility.Private, "Inès"), Token);

    [Given("^« Fraud Scoring API » a quitté Microcks puis y revient, ce que le catalogue ne sait pas encore$")]
    public async Task LeftAndCameBack()
    {
        Host.Loses("Fraud Scoring API");
        await Host.ReadsMicrocksAsync(1);
        Host.HoldsRest("Fraud Scoring API", "1.0.0", "acme/payments-api", Contract(ApiIdentity.Of("Fraud Scoring API", "1.0.0"), PrivateHost, "/scores"));
    }

    [Given(@"^« ([^»]+) » (\S+), (REST|GraphQL), privée, porte dans Microcks le label de payments-team « ([^»]+) »$")]
    public async Task LabelledApiOfPayments(string api, string version, string type, string label)
    {
        labelled = (ApiIdentity.Of(api, version), type, label);
        HoldsLabelled();
        await Host.ReadsMicrocksAsync(1);
        await AssignToPaymentsAsync(api);
        await Host.ReadsMicrocksAsync(1);
        await MakePrivateAsync(api);
        await Host.ReadsMicrocksAsync(1);
    }

    [Given(@"^« ([^»]+) » (\S+), (REST|GraphQL), interne, est de payments-team par son dépôt et porte dans Microcks le label « ([^»]+) »$")]
    public Task LabelledInternalApiOfPayments(string api, string version, string type, string label)
    {
        labelled = (ApiIdentity.Of(api, version), type, label);
        HoldsLabelled("acme/payments-api");
        return Host.ReadsMicrocksAsync(1);
    }

    [Given("^Microcks ne répond plus$")]
    public void MicrocksIsSilent() => Host.FallsSilent();

    [Given("^le catalogue connaît son équipe$")]
    public Task TheCatalogueKnows() => Host.ReadsMicrocksAsync(1);

    [Given("^le catalogue ne connaît pas encore son équipe$")]
    public async Task TheCatalogueDoesNotKnowYet()
    {
        Host.Loses(labelled.Api.Name.Value);
        await Host.ReadsMicrocksAsync(1);
        HoldsLabelled();
    }

    private void HoldsLabelled(string from = "acme/shared-apis")
    {
        var (api, type, label) = labelled;
        if (type == "REST")
        {
            Host.HoldsRest(api.Name.Value, api.Version.Value, from, Contract(api, PrivateHost, "/scores"));
        }
        else
        {
            Host.HoldsGraphQl(api.Name.Value, api.Version.Value, from, Schema(api));
        }

        Host.Labels(api.Name.Value, label);
    }

    [Given(@"^le dépôt de orders-team porte les contrats (REST|GraphQL) de « ([^»]+) » (\S+) et de « ([^»]+) » (\S+)$")]
    public void TheRepositoryHoldsOf(string type, string first, string firstVersion, string second, string secondVersion)
    {
        if (type == "REST")
        {
            TheRepositoryHolds(first, firstVersion, second, secondVersion);
            return;
        }

        repository.Holds("first.graphql", Schema(ApiIdentity.Of(first, firstVersion)));
        repository.Holds("second.graphql", Schema(ApiIdentity.Of(second, secondVersion)));
    }

    [Given(@"^le dépôt de orders-team porte les contrats de « ([^»]+) » (\S+) et de « ([^»]+) » (\S+)$")]
    public void TheRepositoryHolds(string first, string firstVersion, string second, string secondVersion)
    {
        repository.Holds("first.yaml", Contract(ApiIdentity.Of(first, firstVersion), SharedHost, "/scores"));
        repository.Holds("second.yaml", Contract(ApiIdentity.Of(second, secondVersion), SharedHost, "/scores"));
    }

    [Given(@"^un fichier HAR importé dans (\S+) appelle « GET (\S+) »$")]
    public async Task AHarFileIsImported(string teamSpace, string path)
    {
        // payments-team is served at the host of its own API alone: what it sees of its own host is S10.
        var calledHost = teamSpace == "orders-team" ? SharedHost : PrivateHost;
        Assert.Equal(1, (await ImportAsync(new TeamSpaceId(teamSpace), calledHost, path)).Exchanges);
    }

    [When("^(?:Karim|Inès) liste les exemples tirés du trafic$")]
    public async Task ListsTheCandidates() =>
        listed = [.. (await Host.Port<ListTrafficCandidatesUseCase>().ListAsync(Space, Token)).Apis
            .Select(api => (api.Api.Name.Value, $"{string.Join(",", api.Owner.Teams.Select(team => team.Value))} from {api.Source}: {api.Examples().Stream().Count()}"))];

    [When("^(?:Karim|Inès) liste les flux de ses API$")]
    public async Task ListsTheFlows() =>
        listed = [.. (await Host.Port<BindTrafficFlowsUseCase>().BindAsync(Space, Token)).Apis.Select(api => (api.ApiName, $"{string.Join(",", api.Correspondences.Select(one => one.Rule))}: {api.Flows.Count} flows"))];

    [When("^Karim lit les appels comptés de ses API$")]
    public async Task ReadsTheCounts() =>
        listed = [.. (await Host.Port<ReadTrafficCountsUseCase>().HandleAsync(new ReadTrafficCountsQuery(Space), Token)).Apis.Select(api => (api.ApiName, $"{api.Operations.Count} operations"))];

    [When(@"^(?:Karim|Inès) demande une proposition depuis le trafic pour « ([^»]+) » (\S+)$")]
    public async Task Proposes(string api, string version) =>
        refusals.Add(await Record.ExceptionAsync(async () => proposed =
            await Host.Port<ProposeTrafficExamplesUseCase>().HandleAsync(new ProposeTrafficExamplesQuery("p-1", Space, ApiIdentity.Of(api, version)), Token)));

    [When(@"^Karim demande une proposition depuis le trafic pour « ([^»]+) » (\S+), puis pour « ([^»]+) » (\S+)$")]
    public async Task ProposesTwice(string first, string firstVersion, string second, string secondVersion)
    {
        await Proposes(first, firstVersion);
        await Proposes(second, secondVersion);
    }

    [When("^(?:Karim|Inès) importe un fichier HAR vers l'hôte de « Fraud Scoring API »$")]
    public async Task ImportsToThePrivateHost() => reports.Add(await ImportAsync(Space, PrivateHost, "/scores"));

    [When("^Karim importe un fichier HAR vers l'hôte de « Fraud Scoring API », puis vers un hôte inconnu$")]
    public async Task ImportsToTwoHosts()
    {
        await ImportsToThePrivateHost();
        reports.Add(await ImportAsync(Space, "unknown.acme.example", "/scores"));
    }

    [When("^(?:Karim|Inès) lit les modèles de chemins de son trafic$")]
    public async Task ReadsThePatterns() => patterns = await Host.Port<ListPathPatternsUseCase>().ListAsync(Space, Token);

    [When(@"^Inès demande le test Microcks de « ([^»]+) » pour « ([^»]+) » (\S+)$")]
    public async Task AsksTheTest(string operation, string api, string version) =>
        refusals.Add(await Record.ExceptionAsync(async () => test = await Host.Port<ProposeMicrocksTestUseCase>()
            .HandleAsync(new ProposeMicrocksTestQuery(Space, ApiIdentity.Of(api, version), new OperationKey(operation)), Token)));

    [When(@"^Karim demande le test Microcks de « ([^»]+) » pour « ([^»]+) » (\S+), puis pour « ([^»]+) » (\S+)$")]
    public async Task AsksTheTestTwice(string operation, string first, string firstVersion, string second, string secondVersion)
    {
        await AsksTheTest(operation, first, firstVersion);
        await AsksTheTest(operation, second, secondVersion);
    }

    [Then("^les deux demandes sont refusées : Microcks n'a pas ce service$")]
    public void NoService() => Assert.Equal([typeof(MicrocksServiceNotFoundException), typeof(MicrocksServiceNotFoundException)], refusals.Select(refusal => refusal?.GetType()));

    [Then("^les deux demandes sont refusées : Microcks ne répond pas$")]
    public void NoAnswer() => Assert.Equal([typeof(MicrocksUnavailableException), typeof(MicrocksUnavailableException)], refusals.Select(refusal => refusal?.GetType()));

    [Then("^le test de « ([^»]+) » est proposé$")]
    public void TheTestIsProposed(string api)
    {
        Assert.Null(Assert.Single(refusals));
        Assert.Equal(api, test!.ApiName);
    }

    [Then("^le label « ([^»]+) » rattache les flux à « ([^»]+) »$")]
    public void TheLabelBinds(string label, string api) => Assert.Contains("microcks-label", Assert.Single(listed, one => one.Api == api).Told.Split(':')[0].Split(','));

    [Given(@"^le service « ([^»]+) » de orders-team reçoit l'appel « GET (\S+) »$")]
    public void TheServiceIsCalled(string service, string path) =>
        exported = new ObservedExchange("GET", path, null, 200, new Dictionary<string, string>(), null, new Dictionary<string, string>(), """{"score":42}""", service, null, null);

    [When("^Karim liste les exemples tirés de ce flux, puis demande le contrat de « ([^»]+) »$")]
    public async Task ListsThenAsksTheContract(string service)
    {
        var sources = new TrafficDesignSourceReader(Host.Port<ITeamContractSources>(), Host.Port<IContractReaderGateway>(), Host.Port<IMicrocksContractsGateway>(),
            Host.Port<ITrafficMappings>(), new Exported(exported!), Host.Port<IPathDecisionJournalGateway>());
        listed = [.. (await new ListTrafficCandidatesUseCase(sources, Host.Port<IGraphQlTrafficSources>(), person).ListAsync(Space, Token)).Apis.Select(api => (api.Api.Name.Value, string.Empty))];
        refusals.Add(await Record.ExceptionAsync(async () => consolidated =
            await new TrafficContractsOfDesign(sources, Host.Port<IPathPatternSources>(), Host.Port<IGeneratedDocumentWriterGateway>()).ConsolidateAsync(Space, service, Token)));
    }

    [Then("^aucune API n'a d'exemple$")]
    public void NoCandidate() => Assert.Empty(listed);

    [Then("^Foundry propose un contrat depuis le trafic de « ([^»]+) »$")]
    public void AContractIsProposed(string service)
    {
        Assert.Null(Assert.Single(refusals));
        Assert.Equal(service, consolidated!.Flow);
    }

    [When("^Karim audite les contrats de son espace$")]
    public Task Audits() => Host.Port<AuditContractsUseCase>().AuditAsync(Space, Token);

    [Then("^Foundry garde l'audit de « ([^»]+) », pas celui de « ([^»]+) »$")]
    public async Task KeepsTheAuditOf(string api, string other)
    {
        var kept = (await Host.Port<IContractAuditsGateway>().KeptAsync(Space, Token)).Audits.Select(audit => audit.Audit.Contract.Api.Name.Value).ToList();
        Assert.Contains(api, kept);
        Assert.DoesNotContain(other, kept);
    }

    [When("^Foundry compte le trafic$")]
    public async Task FoundryCounts()
    {
        await Host.Port<CountObservedTrafficUseCase>().HandleAsync(new CountObservedTrafficCommand("replica-1", PassId.New()), Token);
        await Host.Port<SumTrafficCountsUseCase>().HandleAsync(new SumTrafficCountsCommand(PassId.New()), Token);
    }

    [Then("^« ([^»]+) » n'y est pas$")]
    public void IsNotListed(string api) => Assert.DoesNotContain(api, listed.Select(one => one.Api));

    [Then("^rien ne nomme (\\S+)$")]
    public void NothingNames(string teamSpace) => Assert.DoesNotContain(listed, one => one.Told.Contains(teamSpace, StringComparison.Ordinal));

    [Then(@"^« ([^»]+) » y est, avec son équipe (\S+)$")]
    public void IsListedWithItsTeam(string api, string teamSpace) => Assert.Equal([(api, teamSpace + " from microcks: 1")], listed);

    [Then("^il y trouve « ([^»]+) » comme « ([^»]+) »$")]
    public void ListedAlike(string first, string second) => Assert.Equal(Assert.Single(listed, one => one.Api == second).Told, Assert.Single(listed, one => one.Api == first).Told);

    [Then("^il reçoit pour « ([^»]+) » la même réponse que pour « ([^»]+) » : aucun exemple à proposer$")]
    public void BothAreNotFound(string hidden, string unknown) =>
        Assert.Equal([hidden, unknown], refusals.Select(refusal => Assert.IsType<TrafficCandidatesNotFoundException>(refusal).Api.Name.Value));

    [Then(@"^la proposition d'exemples de « ([^»]+) » (\S+) est créée$")]
    public void TheProposalIsCreated(string api, string version)
    {
        Assert.Null(Assert.Single(refusals));
        Assert.Equal((api, version, 1), (proposed!.ApiName, proposed.ApiVersion, proposed.Items.Count));
    }

    [Then(@"^les deux fois, (\d+) échange est ajouté et (\d+) requête est ignorée$")]
    public void TheSameReports(int exchanges, int ignored) => Assert.Equal([(exchanges, ignored), (exchanges, ignored)], reports.Select(report => (report.Exchanges, report.Ignored)));

    [Then(@"^(\d+) échange est ajouté$")]
    public void TheReport(int exchanges) => Assert.Equal(exchanges, Assert.Single(reports).Exchanges);

    [Then("^le chemin « /scores/42 » (prend|ne prend pas) le nom du contrat de « Fraud Scoring API »$")]
    public void TheNameOfTheContract(string takes) =>
        Assert.Equal(takes == "prend", Assert.Single(patterns!.Patterns).Pattern.Text() == "/scores/{applicantRisk}");

    [Then(@"^(\S+) lit (\d+) appel de « ([^»]+) » pour « ([^»]+) »$")]
    public async Task TheTeamReads(string teamSpace, int calls, string operation, string api)
    {
        var counts = await new ReadTrafficCountsUseCase(Host.Port<IKeptSummedTrafficCountsGateway>(), Host.Port<ITeamContractSources>(), Host.Port<IContractReaderGateway>(), SignedInUser.MemberOf(teamSpace))
            .HandleAsync(new ReadTrafficCountsQuery(new TeamSpaceId(teamSpace)), Token);
        Assert.Equal(calls, Assert.Single(Assert.Single(counts.Apis, one => one.ApiName == api).Operations, one => one.Operation == operation).Calls);
    }

    /// <summary>
    /// A HAR file of one call imported in this team space, by one of its members: S7 alone has nobody signed in once it is.
    /// </summary>
    private async Task<HarImportReport> ImportAsync(TeamSpaceId teamSpace, string calledHost, string path)
    {
        var har = $$$$"""
            {"log":{"version":"1.2","entries":[{"request":{"method":"GET","url":"https://{{{{calledHost}}}}{{{{path}}}}","headers":[],"queryString":[]},
            "response":{"status":200,"headers":[],"content":{"mimeType":"application/json","text":"{\"score\":\"high\"}"}}}]}}
            """;
        var importing = new ImportHarFileUseCase(Host.Port<IRecordingReaderGateway>(), new ImportedBy(Host.Port<IHarImportSources>(), SignedInUser.MemberOf(teamSpace.Value)),
            Host.Port<ITrafficSettings>(), Host.Port<IExchangeLog>(), Host.Clock);
        return await importing.ImportAsync(teamSpace, Encoding.UTF8.GetBytes(har), Token);
    }

    private static ContractDocument Contract(ApiIdentity api, string server, string path) => new(api.Name.Value + ".yaml", $$"""
        openapi: 3.0.3
        info: { title: {{api.Name.Value}}, version: {{api.Version.Value}} }
        servers: [ { url: 'https://{{server}}' } ]
        paths:
          {{path}}:
            get:
              responses:
                '200':
                  description: ok
                  content:
                    application/json:
                      schema: { type: object, properties: { score: { type: integer } } }
          {{path}}/{applicantRisk}:
            get:
              parameters: [ { name: applicantRisk, in: path, required: true, schema: { type: string } } ]
              responses: { '200': { description: ok } }
        """);

    private static ContractDocument Schema(ApiIdentity api) =>
        new(api.Name.Value + ".graphql", $"# microcksId: {api.Name.Value} : {api.Version.Value}\ntype Query {{ score(id: ID!): Int }}\n");

    /// <summary>The sources of the host, the import made by this member.</summary>
    private sealed class ImportedBy(IHarImportSources sources, SignedInUser member) : IHarImportSources
    {
        public Foundry.Application.Shared.IUserAuthorization User() => member;

        public ValueTask<Foundry.Domain.Traffic.ServedHosts> ServedToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => sources.ServedToAsync(teamSpaceId, cancellationToken);
    }

    /// <summary>One exchange a Collector exported, kept for every team space.</summary>
    private sealed class Exported(ObservedExchange exchange) : IObservedExchanges
    {
        public ValueTask<IReadOnlyList<ObservedExchange>> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => new([exchange]);

        public ValueTask<IReadOnlyList<ReceivedExchange>> ReceivedAfterAsync(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<DateTimeOffset> OldestKeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class NoAuditLog : IContractAuditLog
    {
        public void LeftOut(string key, string reason) => Assert.Fail($"{key} was left out of the audit: {reason}");
    }

    /// <summary>The repository orders-team declares, which holds the contracts given; the other teams declare none.</summary>
    private sealed class RepositoryOfOrders : ITeamSpaceContracts, IRepositoryContractFilesGateway, IRepositoryContractsGateway
    {
        private readonly Dictionary<string, ContractDocument> contracts = [];

        public void Holds(string path, ContractDocument contract) => contracts[path] = contract;

        public ValueTask<DeclaredContractFiles?> DeclaredFilesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            new(teamSpaceId.Value == "orders-team" && contracts.Count > 0
                ? new DeclaredContractFiles(new RepositoryName(Forge.GitHub, "acme/orders-api"), new ContractFilePattern("*.*"))
                : null);

        public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) => new(new RepositoryFiles([.. contracts.Keys], false));

        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) => new(contracts.GetValueOrDefault(location.Path.Value));
    }
}
