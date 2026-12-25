// Bindings of operation-consumers.feature: the services seen calling an operation in the recette traffic, on the page of
// the operation, at the use-case level (EP-003-S01, FR-303, NFR-02, NFR-03). A replica of Foundry (CountingFoundry)
// receives the Collector's exports as the OTLP reader gives them, server and client spans alike, read by the domain of
// Traffic observation into exchanges, and counts them every ten minutes (CountObservedTrafficUseCase) on the in-memory
// shared volume; a pass of the projection (ProjectCatalogueUseCase, then ProjectApiOperationsUseCase) describes the
// operations of acme-payments and reads, through the port of the catalogue and the adapter that asks Test design
// (OperationTrafficOfDesign), the counts every replica kept; Inès reads the page of an operation (ReadApiOperationUseCase).
// By the test placement rules of the repository (AGENTS.md: Foundry.UnitTest runs no container), Microcks, the bindings and
// the stores of the catalogue are the in-memory doubles of CatalogueSources, Microcks holding acme-payments and its 14
// operations from tests/Resources/reference/operation-traffic, which the real OpenAPI reader gives Test design too; the OTLP
// readers are proven by their own tests and the host test of the walking skeleton. The clocks are fixed, the dates in UTC.
using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficCounts;
using Foundry.UnitTest.Authorization;
using Reqnroll;
using ContractDocument = Foundry.Domain.Design.ContractDocument;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-consumers")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class OperationConsumersSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";
    private const string Unidentified = "appelant non identifié";
    private const string CallerHeader = "http.request.header.foundry-caller";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "operation-traffic");

    /// <summary>The words a page that alerts would carry: none of them reaches what the portal sends.</summary>
    private static readonly string[] AlertWords = ["problème", "alert", "alerte", "error", "erreur", "warning"];

    private readonly CatalogueSources sources = new();
    private readonly CountingFoundry foundry = new();
    private readonly InstanceClock passClock = new();
    private readonly InstanceClock readClock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly List<string> carried = [];
    private readonly List<string> privateTexts = [];
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private TeamSpaceId? team;
    private string flow = string.Empty;
    private ApiIdentity? api;
    private ContractDescription? contract;
    private ApiOperationViewModel? page;
    private int traces;

    public OperationConsumersSteps()
    {
        var shapes = new YamlContractShapes();
        var audits = new ImportedContractAudits(
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)));
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(audits),
                sources),
            sources,
            passClock,
            NoProposedApis.Instance);
    }

    /// <summary>
    /// The contract Microcks holds for the catalogue and gives Test design, imported from the repository of its team, and the
    /// flow of the service that serves it in recette bound to it (E2.4).
    /// </summary>
    [Given(@"^le contrat d'(\S+) v(\S+), de (\S+), servi en recette par le service (\S+)$")]
    public async Task TheContractServedInRecette(string name, string version, string owner, string service)
    {
        api = ApiIdentity.Of(name, version);
        team = new TeamSpaceId(owner);
        flow = service;
        var repository = owner + "/" + name;
        sources.Bind(new TeamBinding(team, new RepositoryScope(Forge.GitHub, repository)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, repository)], []));
        var file = $"{name}-{version}.yaml";
        var text = File.ReadAllText(Path.Combine(Contracts, file));
        sources.Hold(api, new ContractDocument(file, text));
        contract = new ContractOperationsDescriptions(new YamlContractDescriptions()).Operations(text);
        foundry.ImportApi(
            api, await new OpenApiContractReader().ReadAsync(new ContractDocument(file, text), TestContext.Current.CancellationToken), team,
            new RepositoryName(Forge.GitHub, repository), new RepositoryScope(Forge.GitHub, repository));
        foundry.BindFlow(api, service);
    }

    [Given(@"^Foundry compte le trafic de recette de (\S+) toutes les (\d+) minutes depuis le " + Day + " à " + Time + "$")]
    public async Task FoundryCountsSince(string owner, int minutes, string day, string time)
    {
        Assert.Equal((Team().Value, TimeSpan.FromMinutes(minutes)), (owner, CountingFoundry.Pass));
        await foundry.Start(At(day, time));
    }

    /// <summary>
    /// The calls of the operation, each the child of a client span of the calling service in the same export (its
    /// <c>parent_span_id</c> the <c>span_id</c> of that client span, in the same trace); a body the scenario writes
    /// (« amount = 4999 et iban = … ») is the body of each request.
    /// </summary>
    [Given("^le " + Day + " à " + Time + @", la recette reçoit ([\d ]+) appels de (\S+) dont les spans clients portent le service ([^\s,]+)$")]
    public Task CallsWithClientSpans(string day, string time, string calls, string operation, string caller) =>
        CallsWithClientSpansCarrying(day, time, calls, operation, caller, string.Empty);

    [Given("^le " + Day + " à " + Time + @", la recette reçoit ([\d ]+) appels de (\S+) dont les spans clients portent le service ([^\s,]+), dont le corps porte (.+)$")]
    public Task CallsWithClientSpansCarrying(string day, string time, string calls, string operation, string caller, string body)
    {
        var request = Body(body);
        return foundry.Receive(At(day, time), Team(), Enumerable.Range(0, Number(calls)).SelectMany(_ =>
        {
            var trace = NextTrace();
            var client = "c" + trace[17..];
            return (IEnumerable<Span>)
            [
                new Span(SpanKind.Client, new SpanAttributes(new Dictionary<string, string>
                {
                    [SpanAttributes.Service] = caller,
                    [SpanAttributes.Trace] = trace,
                    [SpanAttributes.SpanId] = client,
                    ["http.request.method"] = Method(operation),
                })),
                Server(operation, trace, request, new Dictionary<string, string> { [SpanAttributes.ParentSpanId] = client }),
            ];
        }));
    }

    [Given("^le " + Day + " à " + Time + @", la recette reçoit (\d+) appels de (\S+) sans span client, dont l'en-tête Foundry-Caller porte (\S+)$")]
    public Task CallsWithTheCallerHeader(string day, string time, int calls, string operation, string caller) =>
        foundry.Receive(At(day, time), Team(), Enumerable.Range(0, calls).Select(_ =>
            Server(operation, NextTrace(), string.Empty, new Dictionary<string, string> { [CallerHeader] = caller })));

    /// <summary>Calls neither a client span nor the header names the caller of; only their address tells where they came from.</summary>
    [Given("^le " + Day + " à " + Time + @", la recette reçoit (\d+) appels de (\S+) sans span client ni en-tête Foundry-Caller, venus de l'adresse (\S+)$")]
    public Task CallsOfNoNamedCaller(string day, string time, int calls, string operation, string address) =>
        foundry.Receive(At(day, time), Team(), Enumerable.Range(0, calls).Select(_ =>
            Server(operation, NextTrace(), string.Empty, new Dictionary<string, string>
            {
                ["client.address"] = address,
                ["network.peer.address"] = address,
            })));

    /// <summary>The private context of another team: no reading of the page touches it, and none of its words may reach the page.</summary>
    [Given(@"^l'espace de (\S+) contient le dictionnaire « ([^»]+) »$")]
    public void TheTeamSpaceHoldsADictionary(string owner, string dictionary)
    {
        Assert.NotEqual(Team().Value, owner);
        privateTexts.Add(dictionary);
    }

    [Given(@"^la fenêtre observée est de (\d+) jours$")]
    public void TheObservedWindowIs(int days)
    {
        threshold = new StalenessThreshold(TimeSpan.FromDays(days));
        foundry.Settings.Keep(Team(), days);
    }

    /// <summary>The replica counts every ten minutes until the pass, then the pass of the catalogue reads the counts.</summary>
    [Given("^la passe du catalogue le " + Day + " à " + Time + "$")]
    public async Task ThePassOfTheCatalogue(string day, string time)
    {
        var at = At(day, time);
        await foundry.AdvanceTo(at);
        passClock.Now = at;
        readClock.Now = at;
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await new ProjectApiOperationsUseCase(
            sources,
            new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance),
            sources,
            new TestDesignOperationTraffic(new OperationTrafficOfDesign(foundry.Volume), threshold), NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    [When(@"^Inès, de (\S+), ouvre la page de (\S+) le " + Day + " à " + Time + "$")]
    public async Task InesOfHerTeamOpensThePage(string owner, string operation, string day, string time)
    {
        Assert.Equal(Team().Value, owner);
        await InesOpensThePage(operation, day, time);
    }

    [When(@"^Inès ouvre la page de (\S+) le " + Day + " à " + Time + "$")]
    public async Task InesOpensThePage(string operation, string day, string time)
    {
        readClock.Now = At(day, time);
        page = await new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(threshold, readClock), new Uri("https://microcks.acme.internal"), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiOperationQuery(Api().Name, operation), TestContext.Current.CancellationToken);
    }

    /// <summary>« checkout-service · 1 284 appels », in the order of the page; « appelant non identifié » is the calls no service was named the caller of.</summary>
    [Then(@"^la page liste les services consommateurs :$")]
    public void ThePageListsTheConsumers(Table consumers)
    {
        var expected = consumers.Rows.Select(row => (Name: row["consommateur"], Calls: Calls(row["appels"]))).ToList();
        var traffic = Traffic();
        Assert.Equal(expected.Sum(row => row.Calls), traffic.Calls);
        Assert.Equal(
            expected.Where(row => row.Name != Unidentified).Select(row => (row.Name, row.Calls)).ToList(),
            traffic.Consumers.Select(consumer => (consumer.Service, consumer.Calls)).ToList());
        Assert.Equal(expected.Where(row => row.Name == Unidentified).Sum(row => row.Calls), traffic.Unidentified);
    }

    [Then(@"^la liste porte « vu le " + Day + " à " + Time + " »$")]
    public void TheListIsDated(string day, string time) => Assert.Equal(At(day, time), Traffic().CountedAt);

    /// <summary>The calls of no named caller are every call of the operation no service covers: none named after an address or a host.</summary>
    [Then(@"^aucun nom de service n'est déduit pour les (\d+) appels, ni l'adresse (\S+)$")]
    public void NoServiceNameIsDeduced(int calls, string address)
    {
        var traffic = Traffic();
        Assert.Equal((calls, traffic.Calls), (traffic.Unidentified, traffic.Consumers.Sum(consumer => consumer.Calls) + traffic.Unidentified));
        Assert.DoesNotContain(Texts(JsonSerializer.SerializeToNode(Page())), text => text.Contains(address, StringComparison.Ordinal));
    }

    [Then(@"^aucune alerte n'est levée$")]
    public void NoAlertIsRaised()
    {
        // The dated summary of the audit the page of an API carries (EP-001-S24) counts errors and warnings: a fact of the
        // contract, read apart from the traffic, whose words are no alert.
        var node = JsonSerializer.SerializeToNode(Page())!.AsObject();
        node.Remove(nameof(ApiOperationViewModel.Audit));
        var texts = Texts(node);
        Assert.All(AlertWords, word => Assert.DoesNotContain(texts, text => text.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Neither what the portal sends Inès for the page, nor the counts the replicas keep, read by the team space and given by
    /// Test design to the catalogue, hold a value of the traffic or the private context of the calling team: names and
    /// numbers only (NFR-02). The persisted document itself is proved by the tests of its file and SQLite adapters.
    /// </summary>
    [Then(@"^ni (\S+), ni (\S+), ni « ([^»]+) » n'apparaissent dans ce que le portail envoie à Inès, ni dans les comptes gardés$")]
    public async Task NoValueNorPrivateContextIsShownOrKept(string amount, string iban, string dictionary)
    {
        Assert.Equal([amount, iban, dictionary], [.. carried, .. privateTexts]);
        // The counts as the team space reads them, and as Test design gives them to the catalogue.
        var published = await new OperationTrafficOfDesign(foundry.Volume).CountSinceAsync(At("2026-12-01", "08:00"), TestContext.Current.CancellationToken);
        Assert.NotEmpty(published);
        var kept = new List<string> { JsonSerializer.Serialize(foundry.Read(Team())), JsonSerializer.Serialize(published) };
        var sent = Texts(JsonSerializer.SerializeToNode(Page()));
        foreach (var value in (string[])[amount, iban, dictionary, .. dictionary.Split(" : ")])
        {
            Assert.DoesNotContain(sent, text => text.Contains(value, StringComparison.Ordinal));
            Assert.DoesNotContain(kept, document => document.Contains(value, StringComparison.Ordinal));
        }
    }

    [Then(@"^la page montre « aucun consommateur vu dans le trafic », « vu le " + Day + " à " + Time + " »$")]
    public void ThePageShowsNoConsumer(string day, string time)
    {
        var traffic = Traffic();
        Assert.Equal((0, 0, At(day, time)), (traffic.Consumers.Count, traffic.Unidentified, traffic.CountedAt));
    }

    /// <summary>The server span of a call of the operation, from the service that serves the API, in that trace.</summary>
    private Span Server(string operation, string trace, string request, Dictionary<string, string> more)
    {
        var key = Key(operation);
        var attributes = new Dictionary<string, string>(more)
        {
            [SpanAttributes.Service] = flow,
            [SpanAttributes.Trace] = trace,
            [SpanAttributes.SpanId] = "5" + trace[17..],
            ["http.request.method"] = Method(operation),
            ["url.path"] = Concrete().Replace(key[(key.IndexOf(' ', StringComparison.Ordinal) + 1)..], "$1_1"),
            ["http.response.status_code"] = Method(operation) == "POST" ? "201" : "200",
            ["http.request.header.content-type"] = "application/json",
            ["http.response.header.content-type"] = "application/json",
        };
        if (request.Length != 0)
        {
            attributes["http.request.body.content"] = request;
        }
        return new Span(SpanKind.Server, new SpanAttributes(attributes));
    }

    /// <summary>« amount = 4999 et iban = FR76… » as a JSON body, each value kept to look for it later.</summary>
    private string Body(string written)
    {
        if (written.Length == 0)
        {
            return string.Empty;
        }
        var body = new JsonObject();
        foreach (var pair in written.Split(" et "))
        {
            var (name, value) = (pair.Split(" = ")[0], pair.Split(" = ")[1]);
            carried.Add(value);
            body[name] = long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : value;
        }
        return body.ToJsonString();
    }

    private string NextTrace() => (++traces).ToString("x32", CultureInfo.InvariantCulture);

    private string Method(string operation) => Key(operation).Split(' ')[0];

    private string Key(string operation) => Assert.Single(Contract().Operations, described => described.Name == operation).Key;

    private TeamSpaceId Team() => team ?? throw new InvalidOperationException("no contract was imported into Microcks");

    private ApiIdentity Api() => api ?? throw new InvalidOperationException("no contract was imported into Microcks");

    private ContractDescription Contract() => contract ?? throw new InvalidOperationException("no contract was imported into Microcks");

    private ApiOperationViewModel Page() => page ?? throw new InvalidOperationException("the page has not been opened");

    private OperationTrafficViewModel Traffic() =>
        Page().Operation?.Traffic ?? throw new InvalidOperationException("the operation carries no traffic counted");

    /// <summary>« 1 284 appels »: the calls, their digits grouped as the page groups them.</summary>
    private static int Calls(string written) => Number(written[..written.LastIndexOf(' ')]);

    private static int Number(string written) => int.Parse(written.Replace(" ", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>Every name and every text or number a JSON document holds.</summary>
    private static List<string> Texts(JsonNode? node) => node switch
    {
        JsonObject members => [.. members.SelectMany(member => (List<string>)[member.Key, .. Texts(member.Value)])],
        JsonArray items => [.. items.SelectMany(Texts)],
        JsonValue value => [value.ToJsonString().Trim('"')],
        _ => [],
    };

    /// <summary>A parameter of a path template, « {refundId} », written as a value, « refundId_1 ».</summary>
    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex Concrete();
}
