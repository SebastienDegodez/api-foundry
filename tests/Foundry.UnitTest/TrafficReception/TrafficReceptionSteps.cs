using Foundry.UnitTest.Authorization;
// Bindings of traffic-reception.feature.
using Foundry.Application.TeamSpace;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Traffic.Published;
using Foundry.Application.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Foundry.UnitTest.TrafficDeduplication;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.TrafficReception;

/// <summary>
/// Bindings of traffic-reception.feature: the scenarios enter through the use cases <see cref="IngestTracesUseCase"/>,
/// <see cref="KeepQueuedTracesUseCase"/> and <see cref="ForgetExpiredTrafficUseCase"/> and the queries
/// <see cref="ListObservedExchangesUseCase"/> and <see cref="SummarizeTrafficReceptionUseCase"/> of Traffic observation,
/// and through Test design's <see cref="ListTrafficCandidatesUseCase"/> and <see cref="ProposeTrafficExamplesUseCase"/>,
/// wired to <c>ListTeamContracts</c> and the proposal's open host service as the composition root wires them; every
/// gateway is an in-memory double (<see cref="InMemoryTraffic"/>, <see cref="InMemoryTrafficQueue"/>,
/// <see cref="InMemoryContracts"/>).
/// </summary>
[Binding]
public sealed class TrafficReceptionSteps
{
    private const string Token = "fdy_5b0e9c71d4a2e83f2a";
    private const string ResponseBody = "http.response.body.content";
    private const string Millefeuille = "GET /pastry/Millefeuille";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId ClaimsTeam = new("claims-team");
    private static readonly TeamSpaceId BakeryTeam = new("bakery-team");
    private static readonly RepositoryName PastryRepository = new(Forge.GitHub, "payments/api-pastry");
    private static readonly ApiIdentity ApiPastry = ApiIdentity.Of("API Pastry", "2.0");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");

    private readonly InMemoryTraffic traffic = new();
    private readonly InMemoryContracts contracts = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly WrittenExamples written = new();
    private readonly ForgetExpiredTrafficUseCase forgetExpiredTraffic;
    private readonly IngestTracesUseCase ingestTraces;
    private readonly KeepQueuedTracesUseCase keepQueuedTraces;
    private readonly ListObservedExchangesUseCase listObservedExchanges;
    private readonly SummarizeTrafficReceptionUseCase summarizeReception;
    private readonly ListTrafficCandidatesUseCase listTrafficCandidates;
    private readonly ProposeTrafficExamplesUseCase proposeTrafficExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private ReceptionReport? report;
    private Func<Task>? refusedExport;
    private Func<Task>? refusedOpening;
    private ProposalReviewViewModel? proposal;
    private IReadOnlyList<ApiTrafficCandidates>? openedCandidates;

    public TrafficReceptionSteps()
    {
        var queue = new InMemoryTrafficQueue(InMemoryTrafficQueue.Capacity);
        forgetExpiredTraffic = new ForgetExpiredTrafficUseCase(traffic, traffic, traffic);
        ingestTraces = new IngestTracesUseCase(traffic, traffic, traffic, queue);
        keepQueuedTraces = new KeepQueuedTracesUseCase(queue, traffic, traffic, traffic);
        listObservedExchanges = new ListObservedExchangesUseCase(new TrafficObservations(traffic, traffic, traffic), Contributor.OfTheTeam);
        summarizeReception = new SummarizeTrafficReceptionUseCase(traffic, traffic, traffic, traffic, Contributor.OfTheTeam);
        var trafficCandidates = TrafficProposalWiring.Sources(contracts, contractReader, traffic);
        listTrafficCandidates = new ListTrafficCandidatesUseCase(trafficCandidates, new NoGraphQlTraffic(), Contributor.OfTheTeam);
        proposeTrafficExamples = new ProposeTrafficExamplesUseCase(
            new TrafficCandidateSources(trafficCandidates, new NoGraphQlTraffic()), written, new TeamGenerationSettings(new TeamSpaceSettings(new InMemoryTeamFolder(), new NoTeamAiChoices())), new SeededDrawSource(), Contributor.OfTheTeam);
        retrieveProposal = new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam);
    }

    private ReceptionReport Report => report ?? throw new InvalidOperationException("No export kept");

    [Given(@"^le jeton « (\S+) » délivré à payments-team$")]
    public void TheTokenIssuedToPaymentsTeam(string token) => traffic.Issue(new TrafficToken(token), PaymentsTeam);

    [Given(@"^payments-team, dont la configuration lit aussi le corps de réponse sous l'alias « (\S+) »$")]
    public void PaymentsTeamReadsTheResponseBodyUnderAnAlias(string alias) =>
        traffic.Configure(PaymentsTeam, new TrafficSettings(BodyAttributes.WithAliases([], [alias]), RetentionPeriod.DefaultPeriod()));

    [When(@"^le Collector de payments-team exporte avec le jeton « (\S+) » une lecture de Millefeuille : « GET /pastry/Millefeuille », statut (-?\d+), en-tête de réponse « content-type: (\S+) », corps de réponse « (.*) »$")]
    public async Task TheCollectorExportsAMillefeuilleRead(string token, int status, string contentType, string body)
    {
        var payload = traffic.Payload([ObservedSpans.HttpServer(Millefeuille, status,
            new Dictionary<string, string> { ["http.response.header.content-type"] = contentType }, ResponseBody, body)]);
        await ingestTraces.IngestAsync(token, TraceEncoding.Protobuf, () => payload, TestContext.Current.CancellationToken);
        report = (await KeepAsync()).Report;
    }

    [When(@"^le Collector de payments-team exporte (-?\d+) spans HTTP serveur et (-?\d+) spans de requête base de données$")]
    public async Task TheCollectorExportsServerAndDatabaseSpans(int servers, int queries) =>
        report = await Export([.. Enumerable.Range(0, servers).Select(_ => ObservedSpans.MillefeuilleRead()),
            .. Enumerable.Range(0, queries).Select(_ => ObservedSpans.DatabaseQuery())]);

    [When(@"^le Collector de payments-team exporte (-?\d+) spans HTTP serveur « GET /pastry/Millefeuille », dont (-?\d+) portent sous « (\S+) » le corps « (.*) » et (-?\d+) aucun corps$")]
    public async Task TheCollectorExportsSpansWithAndWithoutBody(int servers, int withBody, string alias, string body, int withoutBody)
    {
        var noHeader = new Dictionary<string, string>();
        List<Span> spans =
        [
            .. Enumerable.Range(0, withBody).Select(_ => ObservedSpans.HttpServer(Millefeuille, 200, noHeader, alias, body)),
            .. Enumerable.Range(0, withoutBody).Select(_ => ObservedSpans.HttpServer(Millefeuille, 200, noHeader, alias, null)),
        ];
        Assert.Equal(servers, spans.Count);
        report = await Export(spans);
    }

    [When(@"^un Collector exporte avec le jeton « (\S+) » une lecture de Millefeuille$")]
    public void ACollectorExportsWithAnUnknownToken(string token)
    {
        var payload = traffic.Payload([ObservedSpans.MillefeuilleRead()]);
        refusedExport = () => ingestTraces.IngestAsync(token, TraceEncoding.Protobuf, () => payload, TestContext.Current.CancellationToken).AsTask();
    }

    [Given(@"^payments-team a reçu (-?\d+) lectures de Millefeuille il y a (-?\d+) jours$")]
    public async Task PaymentsTeamReceivedReadsDaysAgo(int reads, int days)
    {
        traffic.TravelTo(InMemoryTraffic.Now - TimeSpan.FromDays(days));
        await Export([.. Enumerable.Range(0, reads).Select(_ => ObservedSpans.MillefeuilleRead())]);
        traffic.TravelTo(InMemoryTraffic.Now);
    }

    [Given(@"^payments-team a reçu ces échanges, chacun avec l'en-tête de requête « (\S+): (.*)» :$")]
    public Task PaymentsTeamReceivedTheseExchanges(string header, string value, DataTable exchanges) =>
        Export([.. exchanges.Rows.Select(row => ObservedSpans.HttpServer(row["requête"], int.Parse(row["statut"], System.Globalization.CultureInfo.InvariantCulture),
            new Dictionary<string, string>
            {
                ["http.request.header." + header] = value.Trim(),
                ["http.response.header.content-type"] = row.TryGetValue("type de contenu", out var type) ? type : "application/json",
                ["http.request.header.x-request-id"] = "4bf92f3577b34da6",
            },
            ResponseBody, row.TryGetValue("corps de réponse", out var body) && body.Length > 0 ? body : null))]);

    [Then(@"^payments-team voit (-?\d+) échange « (\S+) (\S+) », statut (-?\d+), en-tête de réponse « (\S+): (\S+) », corps de réponse « (.*) »$")]
    public async Task PaymentsTeamSeesTheExchange(int count, string method, string path, int status, string header, string value, string body)
    {
        var exchanges = await ExchangesOf(PaymentsTeam);
        Assert.Equal(count, exchanges.Count);
        var exchange = exchanges[0];
        Assert.Equal((method, path, status, value, body),
            (exchange.Method, exchange.Path, exchange.Status, exchange.ResponseHeaders.GetValueOrDefault(header), exchange.ResponseBody));
    }

    [Then(@"claims-team ne voit aucun échange")]
    public async Task ClaimsTeamSeesNoExchange()
    {
        Assert.Empty(await ExchangesOf(ClaimsTeam));
    }

    [Then(@"payments-team ne voit aucun échange")]
    public async Task PaymentsTeamSeesNoExchange()
    {
        Assert.Empty(await ExchangesOf(PaymentsTeam));
    }

    [Then(@"^le rapport de réception compte (-?\d+) échanges et (-?\d+) spans ignorés$")]
    public void TheReceptionReportCounts(int exchanges, int ignored) =>
        Assert.Equal((exchanges, ignored), (Report.Exchanges, Report.IgnoredSpans));

    [Then(@"^payments-team voit (-?\d+) échanges$")]
    public async Task PaymentsTeamSeesExchanges(int count)
    {
        Assert.Equal(count, (await ExchangesOf(PaymentsTeam)).Count);
    }

    [Then(@"^(-?\d+) échanges de payments-team ont pour corps de réponse « (.*) »$")]
    public async Task ExchangesCarryTheBody(int count, string body)
    {
        Assert.Equal(count, (await ExchangesOf(PaymentsTeam)).Count(exchange => exchange.ResponseBody == body));
    }

    [Then(@"^le rapport de réception compte (-?\d+) échange incomplet$")]
    public async Task TheReceptionReportCountsIncomplete(int incomplete)
    {
        Assert.Equal(incomplete, Report.Incomplete);
        Assert.Equal(incomplete, (await Summary()).Incomplete);
    }

    [Then(@"^le journal de payments-team ne garde plus les lectures d'il y a (-?\d+) jours$")]
    public void TheLogForgotTheOldReads(int days)
    {
        Assert.Equal(12, traffic.History(PaymentsTeam).Exchanges().Count);
        Assert.Equal(InMemoryTraffic.Now,
            traffic.History(PaymentsTeam).KeptSince(InMemoryTraffic.Now - TimeSpan.FromDays(days + 1L)).LastReceivedAt());
    }

    [When(@"Foundry oublie le trafic expiré, sans nouvel export")]
    public Task FoundryForgetsExpiredTraffic() => forgetExpiredTraffic.ForgetAsync(TestContext.Current.CancellationToken).AsTask();

    [Then(@"^le journal de payments-team ne garde que les (-?\d+) lectures d'hier$")]
    public void TheLogKeepsOnlyYesterday(int reads) =>
        Assert.Equal((reads, 1), (traffic.History(PaymentsTeam).Exchanges().Count, traffic.TeamSpaces().Count));

    [Then(@"l'export est refusé pour jeton inconnu")]
    public Task TheExportIsRefused() =>
        Assert.ThrowsAsync<TrafficTokenRefusedException>(refusedExport ?? throw new InvalidOperationException("No export"));

    [Then(@"^le rapport de réception de payments-team compte (-?\d+) échanges, (-?\d+) spans ignorés et une rétention de (-?\d+) jours$")]
    public async Task TheSummaryCounts(int exchanges, int ignored, int days)
    {
        var summary = await Summary();
        Assert.Equal((exchanges, ignored, (long)days, InMemoryTraffic.Now.ToUnixTimeSeconds()),
            (summary.Exchanges, summary.IgnoredSpans, summary.RetentionDays, summary.LastReceivedAt?.ToUnixTimeSeconds()));
        Assert.Equal("fdy_••••••••3f2a", summary.MaskedToken);
    }

    [Given(@"^API Pastry 2\.0, avec « GET /pastry » et « GET /pastry/\{name\} », dans le fichier « (\S+) » du dépôt payments/api-pastry lié à payments-team$")]
    public void ApiPastryInTheTeamRepository(string file)
    {
        var document = new ContractDocument(file, "contrat API Pastry 2.0 du dépôt");
        contracts.Record(PaymentsTeam, new TeamSetup(new ContractSource(PastryRepository, new ContractFilePattern(file)), new DeliveryPlan(DeliveryChannel.Named("zip"), null)));
        contracts.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        contracts.Commit(ContractLocation.Of(Forge.GitHub, PastryRepository.Value, "main", file), document);
        contractReader.Prepare(file, PastryContract());
    }

    [Given(@"^API Pastry 2\.0, avec « GET /pastry » et « GET /pastry/\{name\} », importée dans Microcks depuis le dépôt bakery/api-pastry que l'administrateur lie à bakery-team$")]
    public void ApiPastryImportedFromBakery()
    {
        ImportPastryInMicrocks();
        contracts.ImportFrom(ApiPastry, new RepositoryName(Forge.GitHub, "bakery/api-pastry"));
        contracts.Bind(BakeryTeam, new RepositoryScope(Forge.GitHub, "bakery/api-pastry"));
    }

    [Given(@"^API Pastry 2\.0, avec « GET /pastry » et « GET /pastry/\{name\} », importée dans Microcks d'un dépôt qu'aucun espace n'a$")]
    public void ApiPastryWithoutOwner()
    {
        ImportPastryInMicrocks();
        contracts.ImportFrom(ApiPastry, new RepositoryName(Forge.GitHub, "bakery/api-pastry"));
    }

    [Given(@"^API Pastry 2\.0, avec « GET /pastry » et « GET /pastry/\{name\} », importée seulement dans Microcks$")]
    public void ApiPastryOnlyInMicrocks() => ImportPastryInMicrocks();

    [Given(@"^API Pastry 2\.0 est aussi importée dans Microcks$")]
    public void ApiPastryAlsoInMicrocks() => ImportPastryInMicrocks();

    [Given(@"^Order API 1\.3, avec « GET /orders/\{id\} », importée dans Microcks$")]
    public void OrderApiInMicrocks()
    {
        var order = new ContractDocument("Order API-1.3.yaml", "contrat Order API 1.3 de Microcks");
        contracts.ImportApi(OrderApi, order);
        contractReader.Prepare(order.Name, ContractMother.RestContract("Order API 1.3", [new OperationKey("GET /orders/{id}")]));
    }

    [When(@"^Karim ouvre les candidats d'API Pastry 2\.0$")]
    public async Task KarimOpensTheCandidates()
    {
        const string proposalId = "traffic-api-pastry";
        openedCandidates = (await listTrafficCandidates.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Apis;
        await proposeTrafficExamples.HandleAsync(new ProposeTrafficExamplesQuery(proposalId, PaymentsTeam, ApiPastry), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        proposal = await retrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId(proposalId), PaymentsTeam), TestContext.Current.CancellationToken);
    }

    [When(@"^Karim ouvre les candidats d'Order API 1\.3$")]
    public void KarimOpensTheCandidatesOfOrderApi() =>
        refusedOpening = () => proposeTrafficExamples.HandleAsync(new ProposeTrafficExamplesQuery("traffic-order-api", PaymentsTeam, OrderApi), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);

    [Then(@"^l'ouverture est refusée : le trafic n'a donné aucun candidat pour (.+) (\d+\.\d+)$")]
    public async Task TheOpeningIsRefused(string name, string version) =>
        Assert.Equal(ApiIdentity.Of(name, version), (await Assert.ThrowsAsync<TrafficCandidatesNotFoundException>(RefusedOpening)).Api);

    [Then(@"^la proposition d'API Pastry 2\.0 a ces candidats :$")]
    public void TheProposalHasTheseCandidates(DataTable expected)
    {
        Assert.Equal([ApiPastry], OpenedCandidates.Select(candidates => candidates.Api));
        Assert.Equal(
            [.. expected.Rows.Select(row => new[] { row["opération"], row["candidat"], row["technique"], row["incomplet"] })],
            Proposal.Items.Select(item => new[]
            {
                item.Key.Operation.Value,
                item.Key.ItemName.Value,
                item.Technique,
                item.Notes.Any(note => note.Reason == "IncompleteExchange" && note.Path == "response.body") ? "oui" : "non",
            }));
    }

    [Then(@"^le candidat (\S+) de « GET /pastry/\{name\} » a le paramètre name « (.*) » et le corps de réponse « (.*) »$")]
    public void TheCandidateHasItsValues(string candidate, string name, string body)
    {
        var example = written.Named("GET /pastry/{name}", candidate);
        Assert.Equal(name, WrittenExamples.Parameter(example, "name"));
        Assert.Equal(body, example.Response().Payload?.Body?.Json);
    }

    [Then(@"^aucun fichier proposé ne contient « (\S+) » ni « (\S+) »$")]
    public void NoProposedFileHoldsRawTraffic(string header, string secret)
    {
        Assert.NotEmpty(Proposal.Files);
        string[] raw = [header, secret, "4bf92f3577b34da6", "/orders/42"];
        Assert.DoesNotContain(Proposal.Files, file => raw.Any(text => file.Content.Contains(text, StringComparison.Ordinal)));
    }

    [When(@"^Karim tente d'ouvrir les candidats d'API Pastry 2\.0$")]
    public async Task KarimTriesToOpenTheCandidates()
    {
        openedCandidates = (await listTrafficCandidates.ListAsync(PaymentsTeam, TestContext.Current.CancellationToken)).Apis;
        refusedOpening = () => proposeTrafficExamples.HandleAsync(new ProposeTrafficExamplesQuery("traffic-api-pastry", PaymentsTeam, ApiPastry), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
    }

    [Then(@"^seule Order API 1\.3 a des candidats$")]
    public void OnlyTheTeamsApiHasCandidates() =>
        Assert.Equal(
            [(OrderApi, true)],
            OpenedCandidates.Select(candidates => (candidates.Api, candidates.Owner.Admits(PaymentsTeam))));

    [Then(@"^Karim ouvre les candidats d'Order API 1\.3$")]
    public async Task KarimOpensTheTeamsApiCandidates()
    {
        await proposeTrafficExamples.HandleAsync(new ProposeTrafficExamplesQuery("traffic-order-api", PaymentsTeam, OrderApi), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        Assert.Equal(OrderApi, (await retrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId("traffic-order-api"), PaymentsTeam), TestContext.Current.CancellationToken)).Subject.Api);
    }

    [Then(@"^seule API Pastry 2\.0 a des candidats, lue dans le fichier « (\S+) » du dépôt de payments-team$")]
    public void OnlyApiPastryHasCandidatesReadFromTheRepository(string file) =>
        Assert.Equal(
            [(ApiPastry, ApiTrafficCandidates.Git, file, ApiOwner.Of([PaymentsTeam]))],
            OpenedCandidates.Select(candidates => (candidates.Api, candidates.Source, candidates.Contract.Name, candidates.Owner)));

    [Then(@"^la proposition d'API Pastry 2\.0 ne porte aucun avertissement$")]
    public void TheProposalCarriesNoWarning() => Assert.Empty(Proposal.Notes);

    private IReadOnlyList<ApiTrafficCandidates> OpenedCandidates => openedCandidates ?? throw new InvalidOperationException("No candidates opened");

    private ProposalReviewViewModel Proposal => proposal ?? throw new InvalidOperationException("No proposal");

    private Func<Task> RefusedOpening => refusedOpening ?? throw new InvalidOperationException("No opening");

    private void ImportPastryInMicrocks()
    {
        var document = new ContractDocument("API Pastry-2.0.yaml", "contrat API Pastry 2.0 de Microcks");
        contracts.ImportApi(ApiPastry, document);
        contractReader.Prepare(document.Name, PastryContract());
    }

    private static RestContract PastryContract() =>
        ContractMother.RestContract("API Pastry 2.0", [new OperationKey("GET /pastry"), new OperationKey("GET /pastry/{name}")]);

    private async Task<ReceptionReport> Export(IReadOnlyList<Span> spans)
    {
        var payload = traffic.Payload(spans);
        await ingestTraces.IngestAsync(Token, TraceEncoding.Protobuf, () => payload, TestContext.Current.CancellationToken);
        return (await KeepAsync()).Report;
    }

    private async Task<KeptTraces> KeepAsync() =>
        await keepQueuedTraces.KeepAsync(TestContext.Current.CancellationToken) ?? throw new InvalidOperationException("Nothing queued");

    private Task<IReadOnlyList<ObservedExchange>> ExchangesOf(TeamSpaceId teamSpaceId) =>
        listObservedExchanges.ListAsync(teamSpaceId, TestContext.Current.CancellationToken);

    private Task<TrafficReceptionSummaryViewModel> Summary() => summarizeReception.SummarizeAsync(PaymentsTeam, TestContext.Current.CancellationToken).AsTask();
}
