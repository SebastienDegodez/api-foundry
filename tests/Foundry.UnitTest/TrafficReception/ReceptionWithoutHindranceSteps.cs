// Bindings of reception-without-hindrance.feature.
using Foundry.UnitTest.Authorization;
using Foundry.Application.Traffic.Published;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Reqnroll;

namespace Foundry.UnitTest.TrafficReception;

/// <summary>
/// Bindings of reception-without-hindrance.feature: the scenarios enter through the use cases
/// <see cref="IngestTracesUseCase"/> and <see cref="KeepQueuedTracesUseCase"/> and the queries
/// <see cref="ListObservedExchangesUseCase"/> and <see cref="SummarizeTrafficReceptionUseCase"/> of Traffic observation,
/// every gateway an in-memory double (<see cref="InMemoryTraffic"/>, <see cref="InMemoryTrafficQueue"/>) whose queue is
/// admitted by the domain's <see cref="QueueCapacity"/>. The decoding of gRPC and JSON is proven by the infrastructure
/// tests.
/// </summary>
[Binding]
public sealed class ReceptionWithoutHindranceSteps
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId ClaimsTeam = new("claims-team");
    private static readonly Dictionary<TeamSpaceId, string> Tokens = new()
    {
        [PaymentsTeam] = "fdy_5b0e9c71d4a2e83f2a",
        [ClaimsTeam] = "fdy_c1a1m5c1a1m5c1a1m5",
    };

    private const string EclairBody = "{\"name\":\"Eclair\",\"price\":3.2}";

    private readonly InMemoryTraffic traffic = new();
    private readonly ListObservedExchangesUseCase listObservedExchanges;
    private readonly SummarizeTrafficReceptionUseCase summarizeReception;
    private InMemoryTrafficQueue? queue;
    private IngestTracesUseCase? ingestTraces;
    private KeepQueuedTracesUseCase? keepQueuedTraces;
    private Func<Task<QueuedTraces>>? lastExport;
    private IReadOnlyList<Span> lastSpans = [];
    private TeamSpaceId? lastTeam;

    public ReceptionWithoutHindranceSteps()
    {
        listObservedExchanges = new ListObservedExchangesUseCase(new TrafficObservations(traffic, traffic, traffic), Contributor.OfTheTeam);
        summarizeReception = new SummarizeTrafficReceptionUseCase(traffic, traffic, traffic, traffic, Contributor.OfTheTeam);
    }

    private InMemoryTrafficQueue Queue => queue ?? throw new InvalidOperationException("No reception queue");

    private Func<Task<QueuedTraces>> LastExport => lastExport ?? throw new InvalidOperationException("No export");

    [Given(@"^l'administrateur a délivré le jeton « (\S+) » à payments-team et « (\S+) » à claims-team$")]
    public void TheAdministratorIssuedTheTokens(string paymentsToken, string claimsToken)
    {
        traffic.Issue(new TrafficToken(paymentsToken), PaymentsTeam);
        traffic.Issue(new TrafficToken(claimsToken), ClaimsTeam);
    }

    [Given(@"^une file de réception de (-?\d+) spans$")]
    public void AReceptionQueueOf(int spans)
    {
        queue = new InMemoryTrafficQueue(new QueueCapacity(new SpanCount(spans)));
        ingestTraces = new IngestTracesUseCase(traffic, traffic, traffic, queue);
        keepQueuedTraces = new KeepQueuedTracesUseCase(queue, traffic, traffic, traffic);
    }

    [Given(@"^la file de réception tient déjà (-?\d+) spans de (\S+)$")]
    public async Task TheQueueAlreadyHolds(int spans, string team)
    {
        await Export(new TeamSpaceId(team), TraceEncoding.Protobuf, EclairReads(spans))();
        Assert.Equal(new SpanCount(spans), Queue.All());
    }

    [Given(@"payments-team, dont la configuration coupe la réception")]
    public void PaymentsTeamSwitchedItsReceptionOff() => traffic.SwitchOff(PaymentsTeam);

    [When(@"le Collector de payments-team exporte une lecture d'Eclair en protobuf, puis la même en JSON")]
    public async Task TheCollectorExportsTheSameReadInBothEncodings()
    {
        await Export(PaymentsTeam, TraceEncoding.Protobuf, EclairReads(1))();
        await Export(PaymentsTeam, TraceEncoding.Json, EclairReads(1))();
    }

    [When(@"le Collector de payments-team exporte une lecture d'Eclair en JSON annoncée comme du protobuf")]
    public void TheCollectorExportsJsonAnnouncedAsProtobuf()
    {
        var json = traffic.Payload(TraceEncoding.Json, EclairReads(1));
        lastExport = () => Ingest().IngestAsync(Tokens[PaymentsTeam], TraceEncoding.Protobuf, () => json, TestContext.Current.CancellationToken).AsTask();
    }

    [When(@"le Collector de payments-team exporte une lecture d'Eclair en protobuf")]
    public void TheCollectorExportsAnEclairRead() => Export(PaymentsTeam, TraceEncoding.Protobuf, EclairReads(1));

    [When(@"^le Collector de (\S+) exporte (-?\d+) lecture(?:s)? d'Eclair$")]
    public void TheCollectorExportsEclairReads(string team, int reads) =>
        Export(new TeamSpaceId(team), TraceEncoding.Protobuf, EclairReads(reads));

    [When(@"le Collector de payments-team rejoue le même export")]
    public Task TheCollectorReplaysTheSameExport() =>
        Export(lastTeam ?? throw new InvalidOperationException("No export"), TraceEncoding.Protobuf, lastSpans)();

    [When(@"Foundry garde les exports de la file")]
    public async Task FoundryKeepsTheQueuedExports()
    {
        var keep = keepQueuedTraces ?? throw new InvalidOperationException("No reception queue");
        while (await keep.KeepAsync(TestContext.Current.CancellationToken) is not null)
        {
        }
    }

    [Then(@"^payments-team voit (-?\d+) échanges identiques « (\S+) (\S+) », statut (-?\d+), corps de réponse « (.*) »$")]
    public async Task PaymentsTeamSeesIdenticalExchanges(int count, string method, string path, int status, string body)
    {
        var exchanges = await ExchangesOf(PaymentsTeam);
        Assert.Equal(count, exchanges.Count);
        var exchange = exchanges[0];
        Assert.All(exchanges, other => Assert.Equivalent(exchange, other, strict: true));
        Assert.Equal((method, path, status, body), (exchange.Method, exchange.Path, exchange.Status, exchange.ResponseBody));
    }

    [Then(@"l'export est refusé comme illisible")]
    public Task TheExportIsRefusedAsNotReadable() => Assert.ThrowsAsync<TracesNotReadableException>(() => LastExport());

    [Then(@"^l'export est refusé temporairement, avec un délai de reprise de (-?\d+) seconde(?:s)?$")]
    public async Task TheExportIsRefusedForNow(int seconds)
    {
        var before = Queue.All();
        await Assert.ThrowsAsync<TrafficQueueFullException>(() => LastExport());
        Assert.Equal(TimeSpan.FromSeconds(seconds), TrafficQueueFullException.RetryAfter);
        Assert.Equal(before, Queue.All());
    }

    [Then(@"^l'export est refusé : la réception de payments-team est coupée, avec un délai de reprise de (-?\d+) secondes$")]
    public async Task TheExportIsRefusedSwitchedOff(int seconds)
    {
        var refusal = await Assert.ThrowsAsync<TrafficReceptionSwitchedOffException>(() => LastExport());
        Assert.Equal(PaymentsTeam, refusal.TeamSpaceId);
        Assert.Equal(TimeSpan.FromSeconds(seconds), TrafficReceptionSwitchedOffException.RetryAfter);
    }

    [Then(@"l'export n'a pas été lu")]
    public void TheExportWasNotRead() => Assert.Equal(0, traffic.Read);

    [Then(@"l'export est mis en file")]
    public async Task TheExportIsQueued()
    {
        var team = lastTeam ?? throw new InvalidOperationException("No export");
        var before = Queue.Of(team);
        var queued = await LastExport();
        var spans = new SpanCount(lastSpans.Count);
        Assert.Equal((team, spans, before.Plus(spans)), (queued.TeamSpaceId, queued.Spans.Count(), Queue.Of(team)));
    }

    [Then(@"^la file de réception tient (-?\d+) spans$")]
    public void TheQueueHolds(int spans) => Assert.Equal(new SpanCount(spans), Queue.All());

    [Then(@"la file de réception ne tient aucun span")]
    public void TheQueueHoldsNoSpan() => Assert.True(Queue.All().IsNone, Queue.All().ToString());

    [Then(@"payments-team ne voit aucun échange reçu")]
    public async Task PaymentsTeamSeesNoExchange()
    {
        Assert.Empty(await ExchangesOf(PaymentsTeam));
    }

    [Then(@"^(\S+) voit (-?\d+) échanges reçus$")]
    public async Task TeamSeesExchanges(string team, int count)
    {
        Assert.Equal(count, (await ExchangesOf(new TeamSpaceId(team))).Count);
    }

    [Then(@"le récepteur de payments-team se montre coupé")]
    public async Task TheListenerShowsItSwitchedOff()
    {
        Assert.True((await summarizeReception.SummarizeAsync(PaymentsTeam, TestContext.Current.CancellationToken)).SwitchedOff);
        Assert.False((await summarizeReception.SummarizeAsync(ClaimsTeam, TestContext.Current.CancellationToken)).SwitchedOff);
    }

    /// <summary>Prepares the export of these spans by the team's Collector; the scenario sends it, or expects it refused, through <see cref="lastExport"/>.</summary>
    private Func<Task<QueuedTraces>> Export(TeamSpaceId team, TraceEncoding encoding, IReadOnlyList<Span> spans)
    {
        var payload = traffic.Payload(encoding, spans);
        lastTeam = team;
        lastSpans = spans;
        lastExport = () => Ingest().IngestAsync(Tokens[team], encoding, () => payload, TestContext.Current.CancellationToken).AsTask();
        return lastExport;
    }

    private IngestTracesUseCase Ingest() => ingestTraces ?? throw new InvalidOperationException("No reception queue");

    private Task<IReadOnlyList<ObservedExchange>> ExchangesOf(TeamSpaceId teamSpaceId) =>
        listObservedExchanges.ListAsync(teamSpaceId, TestContext.Current.CancellationToken);

    private static List<Span> EclairReads(int reads) =>
        [.. Enumerable.Range(0, reads).Select(_ => ObservedSpans.HttpServer("GET /pastry/Eclair", 200,
            new Dictionary<string, string> { ["http.response.header.content-type"] = "application/json" },
            "http.response.body.content", EclairBody))];
}
