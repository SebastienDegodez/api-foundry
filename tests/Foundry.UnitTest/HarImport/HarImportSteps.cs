using Foundry.UnitTest.Authorization;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic.Published;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Traffic;
// Bindings of har-import.feature.
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Foundry.UnitTest.TrafficDeduplication;
using Foundry.UnitTest.TrafficReception;
using Reqnroll;

namespace Foundry.UnitTest.HarImport;

/// <summary>
/// Bindings of har-import.feature: the scenarios enter through the use case <see cref="ImportHarFileUseCase"/> of Traffic
/// observation, its port <see cref="IHarImportSources"/> answered by <see cref="HarImportSources"/> over Test design's
/// <see cref="ServedHostsOfDesign"/>, as the composition root wires them, and read back through <see cref="ListObservedExchangesUseCase"/> and Test design's
/// <see cref="TrafficCandidates"/>, unchanged; the proposal goes through <see cref="ProposeTrafficExamplesUseCase"/>; every gateway
/// is an in-memory double (<see cref="InMemoryTraffic"/>, <see cref="InMemoryContracts"/>,
/// <see cref="InMemoryRecordings"/>, <see cref="InMemoryContractServers"/>). The HAR format itself is read by
/// <see cref="HarRecordingsTests"/>.
/// </summary>
[Binding]
public sealed class HarImportSteps
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId ClaimsTeam = new("claims-team");
    private static readonly TeamSpaceId BakeryTeam = new("bakery-team");
    private static readonly ApiIdentity ApiPastry = ApiIdentity.Of("API Pastry", "2.0");
    private static readonly ContractDocument PastryContract = new("API Pastry-2.0.yaml", "contrat API Pastry 2.0 de Microcks");

    private readonly InMemoryTraffic traffic = new();
    private readonly InMemoryContracts contracts = new();
    private readonly InMemoryContractServers servers = new();
    private readonly InMemoryRecordings recordings = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly ImportHarFileUseCase importHarFile;
    private readonly ListObservedExchangesUseCase listObservedExchanges;
    private readonly ITrafficDesignSources trafficSources;
    private readonly ListTrafficCandidatesUseCase listTrafficCandidates;
    private readonly ProposeTrafficExamplesUseCase proposeTrafficExamples;
    private readonly InMemoryProposalRepository proposals = new();

    private RecordedSession? session;
    private Func<Task<HarImportReport>>? importing;

    private readonly UserRefusal refusedUser;
    private readonly ServedHostsOfDesign servedHosts;

    public HarImportSteps(UserRefusal refusedUser)
    {
        this.refusedUser = refusedUser;
        var teamContracts = new TeamContractSourcesReader(
            new OwnedApis(contracts, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(contracts)), new InMemoryContractReader()), contracts,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(contracts)), contracts, contracts, contracts);
        servedHosts = new ServedHostsOfDesign(teamContracts, servers);
        importHarFile = ImportingAs(SignedInUser.MemberOf(PaymentsTeam.Value));
        listObservedExchanges = new ListObservedExchangesUseCase(new TrafficObservations(traffic, traffic, traffic), Contributor.OfTheTeam);
        trafficSources = TrafficProposalWiring.Sources(contracts, contractReader, traffic);
        listTrafficCandidates = new ListTrafficCandidatesUseCase(trafficSources, new NoGraphQlTraffic(), Contributor.OfTheTeam);
        proposeTrafficExamples = new ProposeTrafficExamplesUseCase(
            new TrafficCandidateSources(trafficSources, new NoGraphQlTraffic()), new WrittenExamples(),
            new TeamGenerationSettings(new TeamSpaceSettings(new InMemoryTeamFolder(), new NoTeamAiChoices())), new SeededDrawSource(), Contributor.OfTheTeam);
    }

    [Given(@"^API Pastry 2\.0, avec « GET /pastry/\{name\} », servie sur « (\S+) » et importée dans Microcks$")]
    public void ApiPastryServedAndImported(string server)
    {
        contracts.ImportApi(ApiPastry, PastryContract);
        servers.Serve(PastryContract.Name, new Uri(server).Host);
        contractReader.Prepare(PastryContract.Name, ContractMother.RestContract("API Pastry 2.0", [new OperationKey("GET /pastry/{name}")]));
    }

    [Given(@"API Pastry 2.0 n'est servie sur aucun hôte")]
    public void ApiPastryServedNowhere() => servers.ServeNowhere(PastryContract.Name);

    [Given(@"^API Pastry 2\.0 est importée dans Microcks depuis le dépôt « (\S+) », que l'administrateur lie à bakery-team$")]
    public void ApiPastryImportedFromBakery(string repository)
    {
        contracts.ImportFrom(ApiPastry, new RepositoryName(Forge.GitHub, repository));
        contracts.Bind(BakeryTeam, new RepositoryScope(Forge.GitHub, repository));
    }

    [Given(@"^API Pastry 2\.0 déclare la clé d'API « (\S+) » dans l'URL$")]
    public void ApiPastryDeclaresAQueryKey(string name) => servers.DeclareQueryKey(PastryContract.Name, name);

    [Given(@"Microcks ne répond plus à Foundry")]
    public void MicrocksNoLongerAnswers() => contracts.StopMicrocks();

    [Given(@"^le HAR « (\S+) » de (-?\d+) requêtes : (-?\d+) « GET /pastry/Millefeuille » vers « (\S+) », statut (-?\d+), corps de réponse « (.*) », et (-?\d+) « GET /assets/app\.js » vers « (\S+) »$")]
    public void TheRecordedSession(string file, int requests, int pastryCalls, string pastryHost, int status, string body, int assetCalls, string assetHost)
    {
        session = RecordedSession.Of(pastryHost, status, body, pastryCalls).WithAssets(assetHost, assetCalls);
        Assert.Equal(requests, session.Size);
    }

    [Given(@"^(-?\d+) requêtes de « (\S+) » portent l'en-tête « (\S+): (.*)»$")]
    public void RequestsCarryTheHeader(int requests, string file, string header, string value) =>
        session = Session().WithRequestHeader(requests, header, value.Trim());

    [Given(@"^(-?\d+) réponse de « (\S+) » porte l'en-tête « (\S+): (.*)»$")]
    public void AResponseCarriesTheHeader(int responses, string file, string header, string value) =>
        session = Session().WithResponseHeader(responses, header, value.Trim());

    [Given(@"^(-?\d+) requêtes de « (\S+) » visent « (.*)»$")]
    public void RequestsAimAt(int requests, string file, string target) =>
        session = Session().WithTarget(requests, target.Trim());

    [When(@"^Claire importe « (\S+) » dans l'espace de payments-team$")]
    public void ClaireImportsTheFile(string file)
        => importing = () => importHarFile.ImportAsync(PaymentsTeam, recordings.File(file, Session().Recording()), TestContext.Current.CancellationToken).AsTask();

    [When(@"^Karim, Lecteur de payments-team, importe « (\S+) »$")]
    public async Task AReaderImportsTheFile(string file) =>
        refusedUser.Refused = await Record.ExceptionAsync(() => ImportingAs(SignedInUser.ReaderOf(PaymentsTeam.Value))
            .ImportAsync(PaymentsTeam, recordings.File(file, Session().Recording()), TestContext.Current.CancellationToken).AsTask());

    private ImportHarFileUseCase ImportingAs(SignedInUser user) => new(recordings, new HarImportSources(servedHosts, user), traffic, traffic, traffic);

    [Then(@"^le rapport d'import compte (-?\d+) échanges ajoutés$")]
    public async Task TheReportCountsTheAddedExchanges(int exchanges) => Assert.Equal(exchanges, (await Importing()()).Exchanges);

    [Then(@"^le rapport d'import compte (-?\d+) échanges ajoutés et (-?\d+) requêtes ignorées$")]
    public async Task TheReportCountsAddedAndIgnored(int exchanges, int ignored)
    {
        var report = await Importing()();
        Assert.Equal([exchanges, ignored], [report.Exchanges, report.Ignored]);
    }

    [Then(@"^payments-team voit (-?\d+) échanges importés « GET (\S+) », statut (-?\d+), corps de réponse « (.*) »$")]
    public async Task PaymentsTeamSeesTheImportedExchanges(int count, string path, int status, string body)
    {
        var exchanges = await ExchangesOf(PaymentsTeam);
        Assert.Equal(count, exchanges.Count);
        Assert.True(
            exchanges.All(exchange => exchange.Method == "GET" && exchange.Path == path && exchange.Status == status
                && (exchange.ResponseBody ?? "") == body
                && exchange.ResponseHeaders.GetValueOrDefault("content-type") == "application/json"),
            string.Join(", ", exchanges));
    }

    [Then(@"claims-team ne voit aucun échange importé")]
    public async Task ClaimsTeamSeesNoImportedExchange()
    {
        Assert.Empty(await ExchangesOf(ClaimsTeam));
    }

    [Then(@"^payments-team ne voit aucun échange importé « GET (\S+) »$")]
    public async Task PaymentsTeamSeesNoExchangeOf(string path)
    {
        await Importing()();
        Assert.DoesNotContain(await ExchangesOf(PaymentsTeam), exchange => exchange.Path == path);
    }

    [Then(@"payments-team ne voit aucun échange importé")]
    public async Task PaymentsTeamSeesNoImportedExchange()
    {
        Assert.Empty(await ExchangesOf(PaymentsTeam));
    }

    [Then(@"^l'import est refusé : l'en-tête « (\S+) » est à masquer$")]
    public async Task TheImportIsRefused(string header)
    {
        var refusal = await Assert.ThrowsAsync<HarCarriesCredentialsException>(() => Importing()());
        Assert.Equal([header], refusal.Headers);
        Assert.True(!refusal.Message.Contains("eyJ", StringComparison.Ordinal) && !refusal.Message.Contains("SESSION=", StringComparison.Ordinal), refusal.Message);
    }

    [Then(@"^l'import est refusé : le paramètre d'URL « (\S+) » est à masquer$")]
    public async Task TheImportIsRefusedForTheQueryParameter(string parameter)
    {
        var refusal = await Assert.ThrowsAsync<HarCarriesCredentialsException>(() => Importing()());
        Assert.Equal([[], [parameter]], [refusal.Headers, refusal.QueryParameters]);
        Assert.False(refusal.Message.Contains("9f86d081884c7d65", StringComparison.Ordinal), refusal.Message);
    }

    [Then(@"^l'import est refusé : les contrats de « (\S+) » n'ont pas pu être lus$")]
    public async Task TheImportIsRefusedForAnUnreachableSource(string source)
    {
        var refusal = await Assert.ThrowsAsync<ContractSourcesUnreachableException>(() => Importing()());
        Assert.Equal([source], refusal.Sources);
    }

    [Then(@"^aucun échange importé de payments-team ne porte le paramètre d'URL « (\S+) », les autres paramètres restent$")]
    public async Task NoImportedExchangeCarriesTheQueryParameter(string parameter)
    {
        var exchanges = await ExchangesOf(PaymentsTeam);
        Assert.Equal(["lang=fr", "lang=fr"], exchanges.Select(exchange => exchange.Query).OfType<string>());
        Assert.DoesNotContain(exchanges, exchange => (exchange.Query ?? "").Contains(parameter, StringComparison.Ordinal));
    }

    [Then(@"^les échanges importés de payments-team gardent la requête « (.*)»$")]
    public async Task TheImportedExchangesKeepTheQuery(string query)
    {
        var exchanges = await ExchangesOf(PaymentsTeam);
        Assert.Equal([query.Trim(), query.Trim()], exchanges.Select(exchange => exchange.Query).OfType<string>());
    }

    [Then(@"^aucun échange importé de payments-team ne porte l'en-tête « (\S+) »$")]
    public async Task NoImportedExchangeCarriesTheHeader(string header)
    {
        var exchanges = await ExchangesOf(PaymentsTeam);
        Assert.DoesNotContain(exchanges, exchange => exchange.RequestHeaders.ContainsKey(header) || exchange.ResponseHeaders.ContainsKey(header));
        Assert.True(exchanges.All(exchange => exchange.RequestHeaders.ContainsKey("accept")), "the other headers stay");
    }

    private RecordedSession Session() => session ?? throw new InvalidOperationException("no HAR file prepared");

    [Then(@"^les candidats de la technique traffic d'API Pastry 2\.0 pour « (\S+) (.+)» représentent (-?\d+) appels$")]
    public async Task ApiPastryTrafficCandidatesStandFor(string method, string path, int calls)
    {
        await Importing()();
        var pastry = (await listTrafficCandidates.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Apis.First(api => api.Api.Equals(ApiPastry));
        var operation = new OperationKey(method + " " + path.Trim());
        Assert.Equal(calls, pastry.Cases.Stream()
            .Where(found => found.Candidate().Operation().Equals(operation) && found.Candidate().Technique().Text == "traffic")
            .Sum(found => found.Calls().Value));
    }

    [Then(@"^proposer les exemples d'API Pastry 2\.0 depuis payments-team est refusé : elle appartient à bakery-team$")]
    public async Task ProposingIsRefusedOwnedByBakery()
    {
        var refusal = await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(
            () => proposeTrafficExamples.HandleAsync(new ProposeTrafficExamplesQuery("traffic-api-pastry", PaymentsTeam, ApiPastry), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken));
        Assert.Equal(ApiPastry, refusal.Api);
        Assert.Equal([BakeryTeam], refusal.Owner.Teams);
    }

    private Func<Task<HarImportReport>> Importing() => importing ?? throw new InvalidOperationException("no import started");

    private Task<IReadOnlyList<ObservedExchange>> ExchangesOf(TeamSpaceId teamSpace) =>
        listObservedExchanges.ListAsync(teamSpace, TestContext.Current.CancellationToken);
}
