// Bindings of graphql-traffic.feature and graphql-call-writings.feature, graphql-cases.feature, graphql-errors.feature, graphql-values.feature, graphql-unread-calls.feature, graphql-sample.feature: the calls are kept in the in-memory log as the OTLP reception keeps them; the scenarios
// enter through Test design's BindTrafficFlowsUseCase, ListTrafficCandidatesUseCase and ProposeTrafficExamplesUseCase, with the
// readers of the contracts and of the queries, and the writer of the examples file, of production; Microcks, the repository and
// mappings.yaml are in memory. That a real Microcks answers the call is proven by the integration tests. Scenario names start
// with their number (S1_…S77_).
using System.Globalization;
using System.Text;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Traffic;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Foundry.UnitTest.TrafficDeduplication;
using Foundry.UnitTest.TrafficReception;
using Reqnroll;
using YamlDotNet.RepresentationModel;
using static Foundry.Application.Design.TrafficFlowBindingsViewModel;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;
using YamlNode = YamlDotNet.RepresentationModel.YamlNode;

namespace Foundry.UnitTest.GraphQlTraffic;

[Binding, Scope(Tag = "graphql-traffic")]
public sealed class GraphQlTrafficSteps
{
    private const string GraphQlEndpoint = "POST /graphql";
    private const string Nothing = "aucun";
    private const string NotAsked = "FieldsNotAsked";
    private const string OneCall = """{"query":"query($n: String) { claim(number: $n) { number } }","variables":{"n":"CLM-2026-0001"}}""";
    private const string OneAnswer = """{"data":{"claim":{"number":"CLM-2026-0001"}}}""";
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Proposal = new("traffic-claims-graph");
    private static readonly ApiIdentity Graph = ApiIdentity.Of("claims-graph", "1.0.0");
    private static readonly RepositoryName Repository = new(Forge.GitHub, "claims/claims-graph");

    private readonly InMemoryContracts contracts = new();
    private readonly InMemoryObservedCalls traffic = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly List<TrafficMapping> mappings = [];
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly BindTrafficFlowsUseCase bindFlows;
    private readonly ListTrafficCandidatesUseCase listCandidates;
    private readonly ProposeTrafficExamplesUseCase proposeExamples;

    private Exception? refusal;
    private IReadOnlyList<string>? audited;
    private YamlNode? opened;

    public GraphQlTrafficSteps()
    {
        contracts.Bind(Claims, new RepositoryScope(Forge.GitHub, "claims/*"));
        var sources = TrafficProposalWiring.Sources(contracts, new GeneratedContractReader(new OpenApiContractReader()), traffic, new Mappings(mappings));
        var graphQl = TrafficProposalWiring.GraphQl(contracts);
        bindFlows = new BindTrafficFlowsUseCase(sources, graphQl, Contributor.OfTheTeam);
        listCandidates = new ListTrafficCandidatesUseCase(sources, graphQl, Contributor.OfTheTeam);
        proposeExamples = new ProposeTrafficExamplesUseCase(new TrafficCandidateSources(sources, graphQl), new YamlApiExamplesWriter(),
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())), new SeededDrawSource(), Contributor.OfTheTeam);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Given(@"^l'API GraphQL « (\S+) (\S+) » de claims-team, importée dans Microcks$")]
    public void AGraphQlApi(string name, string version) => Import(ApiIdentity.Of(name, version), ClaimsGraph.Schema(version, name));

    [Given(@"^l'API GraphQL « (\S+) (\S+) » de claims-team, importée dans Microcks avec un schéma illisible$")]
    public void AnUnreadableGraphQlApi(string name, string version) => Import(ApiIdentity.Of(name, version), new ContractDocument(name + ".graphql", "type Query {"));

    [Given(@"^l'API GraphQL « (\S+) (\S+) » de claims-team, dont Microcks n'a plus le schéma$")]
    public void ALostGraphQlApi(string name, string version) => Import(ApiIdentity.Of(name, version), null);

    [Given(@"^l'API GraphQL « (\S+) (\S+) », qui n'est à aucune équipe$")]
    public void AnUnownedGraphQlApi(string name, string version)
    {
        contracts.ImportGraphQl(ApiIdentity.Of(name, version), ClaimsGraph.Schema(version, name));
        contracts.ImportFrom(ApiIdentity.Of(name, version), new RepositoryName(Forge.GitHub, "nobody/" + name));
    }

    [Given(@"^l'API REST « (\S+) (\S+) » de claims-team, importée dans Microcks$")]
    public void ARestApi(string name, string version)
    {
        contracts.ImportApi(ApiIdentity.Of(name, version), ClaimsGraph.Rest());
        contracts.ImportFrom(ApiIdentity.Of(name, version), Repository);
    }

    [Given("^l'API GraphQL « Claims graph » du sample$")]
    public async Task TheApiOfTheSample() =>
        Import(ApiIdentity.Of("Claims graph", "1.0.0"), new ContractDocument("claims-graph-1.0.0.graphql", await SampleFileAsync("claims-graph-1.0.0.graphql")));

    [When("^le sample envoie sa session enregistrée$")]
    public async Task TheSampleSendsItsSession() =>
        traffic.Append(Claims, new ReceivedTraffic(traffic.GetUtcNow(),
            new Spans(await new OtlpTraces().SpansAsync(TraceEncoding.Json, Encoding.UTF8.GetBytes(await SampleFileAsync("claims-graph-session.otlp.json")), Token)).Receive(BodyAttributes.Standard())));

    [Given("^aucune correspondance de plus$")]
    public static void NoFurtherCorrespondence()
    {
    }

    [Given("^le label « ([^»]+) » sur l'API GraphQL$")]
    public void ALabel(string label) => contracts.Label(Graph, label);

    [Given(@"^la ligne de mappings\.yaml « ([^»]+) » vers « (\S+) (\S+) »$")]
    public void AMappingLine(string service, string name, string version) => mappings.Add(new TrafficMapping(service, ApiIdentity.Of(name, version)));

    [Given("^le même schéma dans le dépôt de claims-team$")]
    public void TheSchemaInTheRepository()
    {
        const string file = "graph/claims-graph.graphql";
        contracts.Record(Claims, new TeamSetup(new ContractSource(Repository, new ContractFilePattern(file)), new DeliveryPlan(DeliveryChannel.Named("zip"), null)));
        contracts.Commit(ContractLocation.Of(Forge.GitHub, Repository.Value, "main", file), ClaimsGraph.Schema() with { Name = file });
    }

    [Given(@"^l'administrateur a donné « (\S+) » à payments-team$")]
    public void TheApiIsGivenToPayments(string name) => contracts.Assign(new ApiName(name), Payments);

    [Given("^Microcks ne répond plus$")]
    public void MicrocksIsSilent() => contracts.StopMicrocks();

    [Given(@"^claims-team a la graine (\d+)$")]
    public void TheTeamHasASeed(string seed) => teamFolder.Configure(Claims, seed);

    [Given("^claims-team n'a pas de graine$")]
    public void TheTeamHasNoSeed() => teamFolder.ConfigureWithoutSeed(Claims);

    [Given("^le dictionnaire « ([^»]+) » de claims-team donne « ([^»]+) » pour « ([^»]+) »$")]
    public void ADictionary(string file, string value, string field) => teamFolder.AddDictionary(Claims, file, field, [value]);

    [When("^le service « ([^»]+) » reçoit (?:cet appel|ces appels) :$")]
    public void TheServiceReceives(string service, DataTable calls)
    {
        foreach (var call in calls.Rows)
        {
            Receive(Claims, service, 200, Sent(call), Answered(call));
        }
    }

    [When("^le service « ([^»]+) » répond à ces appels :$")]
    public void TheServiceAnswers(string service, DataTable calls)
    {
        foreach (var call in calls.Rows)
        {
            Receive(Claims, service, int.Parse(call["statut"], CultureInfo.InvariantCulture), $$"""{"query":{{System.Text.Json.JsonSerializer.Serialize(call["requête"])}}}""", call["réponse"]);
        }
    }

    [When("^le service « ([^»]+) » reçoit ces appels, chacun plusieurs fois :$")]
    public void TheServiceReceivesManyTimes(string service, DataTable calls)
    {
        foreach (var call in calls.Rows)
        {
            traffic.Receive(Claims, int.Parse(call["fois"], CultureInfo.InvariantCulture), service, GraphQlEndpoint, (200, Sent(call), Answered(call)));
        }
    }

    private static string Sent(DataTableRow call) => $$"""{"query":{{System.Text.Json.JsonSerializer.Serialize(call["requête"])}},"variables":{{call["variables"]}}}""";

    private static string Answered(DataTableRow call) => $$"""{"data":{{call["data"]}}}""";

    [When("^le service « ([^»]+) » reçoit un appel de « claim »$")]
    public void TheServiceReceivesACall(string service) => Receive(Claims, service, 200, OneCall, OneAnswer);

    [When("^le service « ([^»]+) » de payments-team reçoit un appel de « claim »$")]
    public void AnotherTeamReceivesACall(string service) => Receive(Payments, service, 200, OneCall, OneAnswer);

    [When("^le service « ([^»]+) » reçoit une lecture « (GET [^»]+) »$")]
    public void TheServiceReceivesARead(string service, string request) => traffic.Receive(Claims, 1, service, request, (200, string.Empty, """{"number":"CLM-2026-0001"}"""));

    [When("^le service « ([^»]+) » reçoit la lecture « (GET [^»]+) » et répond (.+)$")]
    public void TheServiceReceivesAQueryInTheAddress(string service, string request, string answered) => traffic.Receive(Claims, 1, service, request, (200, string.Empty, answered));

    [When(@"^le service « ([^»]+) » reçoit le corps (.+) et répond (\d+) et (.+)$")]
    public void TheServiceReceivesTheBody(string service, string sent, int status, string answered) => Receive(Claims, service, status, Body(sent), Body(answered));

    [When("^le service « ([^»]+) » reçoit « ((?:DELETE|PUT) [^»]+) » sans rien répondre$")]
    public void TheServiceReceivesAnotherMethod(string service, string request) => traffic.Receive(Claims, 1, service, request, (200, string.Empty, string.Empty));

    [When("^Karim importe un fichier HAR qui contient un appel de « claim »$")]
    public void AHarFile()
    {
        var call = Exchange.Imported(
            new ExchangeRequest(new RequestLine(new HttpMethod("POST"), new RequestTarget("/graphql", null)), Message(OneCall)),
            new ExchangeResponse(new StatusCode(200), Message(OneAnswer)));
        traffic.Append(Claims, new ReceivedTraffic(traffic.GetUtcNow(), new Reception(new Exchanges([call]), new IgnoredSpans(0))));

        static HttpMessage Message(string body) => new(new Headers(new Dictionary<string, string>()), new MessageBody(body));
    }

    [When(@"^Karim ouvre les candidats de « ([^»]+) (\S+) »$")]
    public Task KarimOpens(string name, string version) => OpenAsync(Claims, ApiIdentity.Of(name, version));

    [When(@"^Nadia, de payments-team, ouvre les candidats de « (\S+) (\S+) »$")]
    public async Task NadiaOpens(string name, string version) => refusal = await Record.ExceptionAsync(() => OpenAsync(Payments, ApiIdentity.Of(name, version)));

    [When("^Karim demande les contrats que l'audit lit$")]
    public async Task TheAuditReads()
    {
        var teamContracts = TrafficProposalWiring.TeamContracts(contracts);
        audited = [.. (await new DesignTeamContracts(new TeamContractsOfDesign(teamContracts)).OfAsync(Claims, Token)).Contracts.Select(contract => contract.Artifact)];
    }

    [Then("^ces candidats sont proposés :$")]
    public async Task TheseCandidates(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["opération"], row["candidat"], row["technique"], (int?)int.Parse(row["appels"], CultureInfo.InvariantCulture))),
        (await ReviewAsync()).Items.Select(item => (item.Key.Operation.Value, item.Key.ItemName.Value, item.Technique, (int?)item.RepresentedCalls?.Count)));

    [Then("^l'exemple « ([^»]+) » de « ([^»]+) » envoie « ([^»]+) » avec (.+)$")]
    public async Task TheExampleSends(string example, string field, string query, string variables)
    {
        opened = await ExampleAsync(field, example);
        var body = opened["request"]["body"];
        Assert.Equal(query, ((YamlScalarNode)body["query"]).Value);
        Assert.Equal(variables == "aucune variable" ? null : variables, ((YamlMappingNode)body).Children.TryGetValue("variables", out var sent) ? Json(sent) : null);
    }

    [Then(@"^il répond (\d+) et (.+)$")]
    public void ItAnswers(string status, string body) =>
        Assert.Equal((status, "application/json", body), (Text(opened!["response"]["status"]), Text(opened["response"]["mediaType"]), Json(opened["response"]["body"])));

    [Then(@"^l'exemple « ([^»]+) » répond (\d+) et (.+)$")]
    public async Task TheExampleAnswers(string example, string status, string body)
    {
        var item = (await ReviewAsync()).Items.Single(item => item.Key.ItemName.Value == example);
        opened = await ExampleAsync(item.Key.Operation.InExamplesFile(), example);
        ItAnswers(status, body);
    }

    [Then("^les exemples répondent (.+)$")]
    public async Task TheExamplesAnswer(string bodies)
    {
        List<string> given = [];
        foreach (var item in (await ReviewAsync()).Items)
        {
            given.Add(Json((await ExampleAsync(item.Key.Operation.InExamplesFile(), item.Key.ItemName.Value))["response"]["body"]));
        }

        Assert.Equal(bodies.Split(" puis "), given);
    }

    [Then("^la revue note seulement : (.+)$")]
    public async Task TheReviewNotesOnly(string notes) => Assert.Equal(notes == "rien" ? [] : [notes],
        (await NotesAsync()).Select(note => note.Path + " " + note.Reason));

    [Then("^ces valeurs ont une origine :$")]
    public async Task TheseValuesComeFrom(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["valeur"], row["origine"])),
        Assert.Single((await ReviewAsync()).Items).Values.Select(value => (value.Path, value.Sourced.Origin)));

    [Then("^les contrôles de la livraison trouvent seulement : (.+)$")]
    public async Task TheChecksFindOnly(string places) => Assert.Equal(places == "rien" ? [] : [places], await FindingsAsync());

    [Then("^chaque valeur vient du trafic :$")]
    public async Task EachValueComesFromTheTraffic(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["valeur"], "traffic")),
        Assert.Single((await ReviewAsync()).Items).Values.Select(value => (value.Path, value.Sourced.Origin)));

    [Then("^la revue dit « ([^»]+) » hors du contrat, et rien d'autre$")]
    public Task TheValueIsOutsideTheContract(string path) => TheOnlyNoteIs(path, "OutsideContract");

    [Then("^la revue demande de compléter « ([^»]+) »$")]
    public Task TheValueIsToComplete(string path) => TheOnlyNoteIs(path, "MaskedValueToComplete");

    [Then("^la revue dit « ([^»]+) » écrit comme une expression que Foundry n'a pas écrite$")]
    public Task TheValueIsATemplate(string path) => TheOnlyNoteIs(path, "ObservedTemplate");

    [Then("^aucune valeur n'est à compléter$")]
    public async Task NothingIsToComplete() => Assert.DoesNotContain((await ReviewAsync()).Items.SelectMany(item => item.Notes), note => note.Reason == "MaskedValueToComplete");

    [Then("^les valeurs remplacées sont :$")]
    public async Task TheseValuesAreReplaced(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["valeur"], row["origine"])),
        (await ReviewAsync()).Items.SelectMany(item => item.Values).Where(value => value.Sourced.Origin != "traffic").Select(value => (value.Path, value.Sourced.Origin)));

    [Then("^la proposition dit « ([^»]+) »$")]
    public async Task TheProposalSays(string reason) => Assert.Equal([reason], (await ReviewAsync()).Notes.Select(note => note.Reason));

    [Then("^la proposition ne dit rien de plus$")]
    public async Task TheProposalSaysNothing() => Assert.Empty((await ReviewAsync()).Notes);

    [Then("^la revue dit qu'il manque l'exemple de (.+), de mêmes arguments qu'un autre$")]
    public async Task AnExampleIsLeftOut(string operation) => Assert.Equal([(operation, "same-arguments")],
        (await ReviewAsync()).Uncovered.Select(gap => (gap.Operation().Value, gap.Reason())));

    [Then("^la revue dit « ([^»]+) » laissé de côté, car demandé avec des arguments$")]
    public Task TheFieldIsLeftOut(string path) => TheOnlyNoteIs(path, "FieldWithArgumentsLeftOut");

    private async Task TheOnlyNoteIs(string path, string reason) =>
        Assert.Equal([(path, reason)], (await NotesAsync()).Where(note => note.Reason != NotAsked).Select(note => (note.Path, note.Reason)));

    [Then("^aucune valeur n'est dite hors du contrat$")]
    public async Task NothingIsOutsideTheContract() => Assert.DoesNotContain(await NotesAsync(), note => note.Reason != NotAsked);

    [Then("^la revue dit que ces champs n'ont pas été demandés : (.+)$")]
    public async Task TheseFieldsWereNotAsked(string fields) => Assert.Equal(fields == Nothing ? [] : fields.Split(", "),
        (await NotesAsync()).Where(note => note.Reason == NotAsked).Select(note => note.Path["response.body.data.claim.".Length..]));

    [Then("^les contrôles de la livraison ne trouvent rien$")]
    public async Task TheChecksFindNothing() => Assert.Empty(await FindingsAsync());

    [Then("^les contrôles de la livraison trouvent « ([^»]+) »$")]
    public async Task TheChecksFind(string place) => Assert.Equal([place], await FindingsAsync());

    [Then("^la revue annonce le premier exemple toujours rendu pour (.+)$")]
    public async Task TheFirstExampleIsAlwaysGiven(string operation) => Assert.Equal(operation == "aucune opération" ? [] : [operation + " MockAnswersFirstExample"],
        (await ReviewAsync()).Notices.Select(notice => notice.Operation.Value + " " + notice.Reason));

    [Then(@"^« (\S+) (\S+) » écarte (\d+) appels, de mêmes arguments qu'un autre exemple$")]
    public async Task CallsOfTheSameArguments(string name, string version, long calls) =>
        Assert.Equal(calls, (await CandidatesAsync()).Apis.Single(api => Named(api.Api) == name + " " + version).Cases.CallsOfSameArguments());

    [Then(@"^« (\S+) (\S+) » n'écarte aucun appel$")]
    public Task NoCallIsLeft(string name, string version) => CallsOfTheSameArguments(name, version, 0);

    [Then("^la revue annonce les exemples d'une API GraphQL$")]
    public async Task TheReviewIsOfGraphQl() => Assert.Equal(ContractProtocol.GraphQl, (await ReviewAsync()).Protocol);

    [Then(@"^le flux « ([^»]+) » est rattaché à « (\S+) (\S+) » par « ([^»]+) », avec (\d+) échanges?$")]
    public async Task TheFlowIsBound(string service, string name, string version, string rule, int exchanges)
    {
        var bindings = await bindFlows.BindAsync(Claims, Token);
        Assert.Empty(bindings.Unmatched);
        Assert.Equal([(name + " " + version, new BoundFlowView(service, rule, exchanges))],
            bindings.Apis.SelectMany(api => api.Flows.Select(flow => (api.ApiName + " " + api.ApiVersion, flow))));
    }

    [Then("^le flux « ([^»]+) » n'est rattaché à aucune API, et aucune n'est dite inconnue$")]
    public Task TheFlowWaits(string service) => TheFlowIsUnmatched(service, Claims);

    [Then("^le flux « ([^»]+) » de payments-team n'est rattaché à aucune API$")]
    public Task TheFlowOfPaymentsIsUnmatched(string service) => TheFlowIsUnmatched(service, Payments);

    [Then(@"^« (\S+) (\S+) » a 1 candidat$")]
    [Then(@"^« (\S+) (\S+) » a 1 candidat, pour 1 appel$")]
    public async Task TheApiHasOneCandidate(string name, string version) =>
        Assert.Equal([(name + " " + version, 1)], (await CandidatesAsync()).Apis.SelectMany(api => api.Cases.Stream().Select(found => (Named(api.Api), found.Calls().Value))));

    [When(@"^le service « ([^»]+) » reçoit une requête de (\d+) caractères$")]
    public void TheServiceReceivesALongQuery(string service, int length) => Ask(service, "{ claim { number } }".PadRight(length), OneAnswer);

    [When(@"^le service « ([^»]+) » reçoit une requête imbriquée (\d+) fois$")]
    public void TheServiceReceivesANestedQuery(string service, int depth) => Ask(service, string.Concat(Enumerable.Repeat("{ a", depth)) + new string('}', depth), OneAnswer);

    [When(@"^le service « ([^»]+) » reçoit une réponse de (\d+) objets à une requête de (\d+) champs$")]
    public void TheServiceGivesALargeAnswer(string service, int objects, int fields) => Ask(service,
        "{ claims { " + string.Concat(Enumerable.Repeat("number ", fields)) + "} }", "{\"data\":{\"claims\":[" + string.Join(',', Enumerable.Repeat("{\"number\":\"1\"}", objects)) + "]}}");

    [Then(@"^« ([^»]+) (\S+) » a (\d+) candidats? et ces appels non lus :$")]
    public async Task TheseCallsWereNotRead(string name, string version, int candidates, DataTable expected)
    {
        var api = await ApiAsync(name, version);
        Assert.Equal(candidates, api.Cases.Stream().Count());
        Assert.Equal(expected.Rows.Select(row => (row["raison"], long.Parse(row["appels"], CultureInfo.InvariantCulture))), api.Unread.Select(unread => (unread.Reason.Text(), unread.Calls)));
    }

    [Then(@"^l'ouverture de « (\S+) (\S+) » est refusée, faute de candidat$")]
    public async Task TheOpeningIsRefusedWithoutCandidate(string name, string version)
    {
        refusal = await Record.ExceptionAsync(() => OpenAsync(Claims, ApiIdentity.Of(name, version)));
        TheOpeningIsRefused(name, version);
    }

    [Then(@"^« (\S+) (\S+) » n'a aucun candidat$")]
    public async Task TheApiHasNoCandidate(string name, string version) => Assert.DoesNotContain(name + " " + version, (await CandidatesAsync()).Apis.Where(api => api.Cases.Stream().Any()).Select(api => Named(api.Api)));

    [Then(@"^« (\S+) (\S+) » n'est pas listée$")]
    public async Task TheApiIsNotListed(string name, string version) => Assert.DoesNotContain(name + " " + version, (await CandidatesAsync()).Apis.Select(api => Named(api.Api)));

    [Then("^les API qui ont des candidats sont « ([^»]+) »$")]
    public async Task TheApisWithCandidates(string names) => Assert.Equal(names.Split(", "), (await CandidatesAsync()).Apis.Select(api => Named(api.Api)));

    [Then("^ils viennent de « ([^»]+) », selon « ([^»]+) »$")]
    public async Task TheyComeFrom(string source, string file)
    {
        var api = Assert.Single((await CandidatesAsync()).Apis);
        Assert.Equal((source, file, true), (api.Source, api.Contract.Name, api.Owner.Admits(Claims)));
    }

    [Then("^la source « ([^»]+) » est dite non jointe$")]
    public async Task TheSourceIsUnreached(string source) => Assert.Equal([source], (await CandidatesAsync()).Unreached);

    [Then(@"^l'ouverture est refusée : aucun candidat du trafic pour « (\S+) (\S+) »$")]
    public void TheOpeningIsRefused(string name, string version) => Assert.Equal(ApiIdentity.Of(name, version), Assert.IsType<TrafficCandidatesNotFoundException>(refusal).Api);

    [Then("^l'audit lit seulement « ([^»]+) »$")]
    public void TheAuditReadsOnly(string contract) => Assert.Equal([contract], audited!);

    private void Import(ApiIdentity api, ContractDocument? schema)
    {
        contracts.ImportGraphQl(api, schema);
        contracts.ImportFrom(api, Repository);
    }

    private void Receive(TeamSpaceId team, string service, int status, string sent, string answered) =>
        traffic.Receive(team, 1, service, GraphQlEndpoint, (status, sent, answered));

    private void Ask(string service, string query, string answered) =>
        Receive(Claims, service, 200, $$"""{"query":{{System.Text.Json.JsonSerializer.Serialize(query)}}}""", answered);

    private async Task<ApiTrafficCandidates> ApiAsync(string name, string version) => (await CandidatesAsync()).Apis.Single(api => Named(api.Api) == name + " " + version);

    private static Task<string> SampleFileAsync(string name) => File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "GraphQlTraffic", "sample", name), Token);

    private static string Body(string written) => written switch
    {
        Nothing => string.Empty,
        "un corps trop imbriqué" => "{\"data\":" + string.Concat(Enumerable.Repeat("{\"a\":", 20)) + "1" + new string('}', 21),
        _ => written,
    };

    private async Task OpenAsync(TeamSpaceId team, ApiIdentity api) =>
        await proposeExamples.HandleAsync(new ProposeTrafficExamplesQuery(Proposal.Value, team, api), Token).SubmittedIn(proposals, Token);

    private async Task TheFlowIsUnmatched(string service, TeamSpaceId team)
    {
        var bindings = await bindFlows.BindAsync(team, Token);
        Assert.Empty(bindings.Apis.SelectMany(api => api.Flows));
        Assert.Equal((service, null), bindings.Unmatched.Select(flow => (flow.Service, flow.UnknownApi)).Single());
    }

    private async Task<TrafficCandidateList> CandidatesAsync() => await listCandidates.ListAsync(Claims, Token);

    private async Task<ProposalReviewViewModel> ReviewAsync() => await RetrieveProposalUseCase
        .WithAcceptance(proposals, ITeamAcceptanceRules.Denied, Contributor.OfTheTeam, new ParsedContractProtocols())
        .HandleAsync(new RetrieveProposalQuery(Proposal, Claims), Token);

    private async Task<YamlNode> ExampleAsync(string field, string example)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader((await ReviewAsync()).Files.Single().Content));
        return stream.Documents[0].RootNode["operations"][field][example];
    }

    private async Task<IReadOnlyList<ItemNote>> NotesAsync() => [.. Assert.Single((await ReviewAsync()).Items).Notes];

    private async Task<IEnumerable<string>> FindingsAsync()
    {
        var file = (await ReviewAsync()).Files.Single();
        var schema = ClaimsGraph.Schema();
        return new ParsedDeliveryChecks().Check(new DeliveryCandidate(new DeliveryContent(new ProposedContent(
                    new ProposalSubject(Graph, new FileStem("claims-graph-1.0.0")), new ProposedFiles([new ProposedFile(file.Path, file.Content)]), new CoverageReport([])),
                new PullRequestText("foundry: examples", string.Empty)), new SourceContract(schema.Name, schema.Content)))
            .Results().SelectMany(result => result.Findings).Select(finding => finding.Detail());
    }

    private static string Named(ApiIdentity api) => api.Name.Value + " " + api.Version.Value;

    private static string? Text(YamlNode node) => ((YamlScalarNode)node).Value;

    /// <summary>The value as compact JSON: a plain scalar is a number, a boolean or null, a quoted one a text.</summary>
    private static string Json(YamlNode node) => node switch
    {
        YamlMappingNode members => "{" + string.Join(',', members.Children.Select(member => Quoted(Text(member.Key)!) + ":" + Json(member.Value))) + "}",
        YamlSequenceNode elements => "[" + string.Join(',', elements.Children.Select(Json)) + "]",
        YamlScalarNode { Style: YamlDotNet.Core.ScalarStyle.Plain } scalar when scalar.Value is "null" or "true" or "false" or "" || double.TryParse(scalar.Value, CultureInfo.InvariantCulture, out _) => scalar.Value is { Length: > 0 } plain ? plain : "null",
        _ => Quoted(Text(node)!),
    };

    private static string Quoted(string text) => "\"" + text.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    /// <summary>The section <c>traffic</c> of the <c>.foundry/mappings.yaml</c> of the team.</summary>
    private sealed class Mappings(List<TrafficMapping> lines) : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => new(new TrafficMappings([.. lines]));
    }
}
