using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Design;
// Bindings of field-divergences.feature: the Collector's exports are kept in the in-memory DivergenceTraffic as the OTLP
// reception keeps them; the scenarios enter through Test design's ListFieldDivergencesUseCase, wired to the published
// queries of Traffic observation and Team context as the composition root wires them. Microcks and the bindings are the
// in-memory CorrectionSources; the contracts are those OrderContracts gives the in-memory contract reader; no person
// decided any path pattern.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Design;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;
using Reqnroll;
using static Foundry.Application.Design.FieldDivergenceListViewModel;
using static Foundry.UnitTest.FieldDivergences.DivergenceTraffic;
using ContractReferences = Foundry.Domain.Contract.ContractReferences;
using Foundry.Application.TeamSpace;

namespace Foundry.UnitTest.FieldDivergences;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class FieldDivergencesSteps
{
    private const string Customer = "\"customer\":{\"id\":\"C-1042\",\"email\":\"lea.durand@example.com\"}";
    private const string WithoutEmail = "\"customer\":{\"id\":\"C-1042\"}";
    private const string CreateOrder = "POST /orders";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId ShopTeam = new("shop-team");
    private static readonly Dictionary<string, string> Impacts = new() { ["cassant"] = "breaking", ["non cassant"] = "non-breaking" };
    private static readonly Dictionary<string, string> Levels = new() { ["erreur"] = "error", ["avertissement"] = "warning", ["info"] = "info" };
    private static readonly Dictionary<string, string> NoHeader = [];

    private static readonly Dictionary<string, AdditionalProperties> Admissions = new()
    {
        ["libre"] = AdditionalProperties.Unspecified(),
        ["fermé par additionalProperties: false"] = AdditionalProperties.Forbidden(),
        ["ouvert par additionalProperties: true"] = AdditionalProperties.Admitted(),
    };

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly DivergenceTraffic traffic = new();
    private readonly ListFieldDivergencesUseCase listDivergences;

    private FieldDivergenceListViewModel? listed;
    private DivergenceView? divergence;
    private IReadOnlyList<int> withoutEmail = [];

    public FieldDivergencesSteps()
    {
        var teamContracts = new TeamContractSourcesReader(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
            sources,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(sources)),
            sources,
            sources,
            sources);
        listDivergences = new ListFieldDivergencesUseCase(new TrafficDesignSourceReader(
            teamContracts,
            contractReader,
            sources,
            new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new NoTrafficMappings())),
            new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic)),
            new NoPathDecisions()), Contributor.OfTheTeam);
    }

    private FieldDivergenceListViewModel Listed => listed ?? throw new InvalidOperationException("the divergences were not opened");

    private DivergenceView Divergence => divergence ?? throw new InvalidOperationException("no divergence read");

    [Given(@"^Order API 1\.3, importée dans Microcks sans dépôt, donc commune, dont « POST /orders » exige « customer » avec « customer\.id » et « customer\.email », borne « total » entre 0 et 100000 et répond 201 avec « status » parmi PENDING et PAID, et dont « GET /orders/\{orderId\} » lit une commande$")]
    public void OrderApi() => ImportApi(OrderContracts.OrderApiIdentity, OrderContracts.OrderApi());

    [Given(@"^le flux « ([^»]+) » rattaché à Order API 1\.3 par le label foundry-service-name de son APIMetadata$")]
    public void ALabel(string service) => sources.Label(OrderContracts.OrderApiIdentity, "foundry-service-name=" + service.Trim());

    [Given(@"^Shop API 1\.0, dont « POST /baskets » répond 201, importée dans Microcks depuis le dépôt shop/shop-api que l'administrateur lie à shop-team$")]
    public void ShopApiOfShopTeam()
    {
        ImportApi(OrderContracts.ShopApiIdentity, OrderContracts.ShopApi());
        sources.ImportFrom(OrderContracts.ShopApiIdentity, new RepositoryName(Forge.GitHub, "shop/shop-api"));
        sources.Bind(ShopTeam, new RepositoryScope(Forge.GitHub, "shop/*"));
    }

    [Given(@"^(.+) (\d+\.\d+), importée dans Microcks, que Foundry ne lit pas comme un contrat REST$")]
    public void ANonRestApi(string name, string version)
    {
        var api = ApiIdentity.Of(name.Trim(), version);
        ImportApi(api, OrderContracts.ShopApi());
        contractReader.DeclareNonRest(api.Name.Value + "-" + api.Version.Value + ".yaml");
    }

    [Given(@"^Legacy API 1\.0, importée dans Microcks, dont l'opération « ([^»]+) » n'a ni méthode ni chemin, rattachée au flux « ([^»]+) »$")]
    public void LegacyApiWhoseComparisonFails(string operation, string flow)
    {
        var api = ApiIdentity.Of("Legacy API", "1.0");
        ImportApi(api, OrderContracts.Unmatchable(api, operation));
        sources.Label(api, "foundry-service-name=" + flow);
    }

    [When(@"^le Collector de payments-team exporte 2 appels « GET /legacy » du flux « ([^»]+) »$")]
    public void TwoLegacyCalls(string flow) =>
        traffic.Export(PaymentsTeam, flow, Enumerable.Range(1, 2).Select(_ => new ServerCall("GET", "/legacy", "", 200, "", "", NoHeader)));

    [When(@"^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer\.email », chacune dans sa trace$")]
    public void FortyCreationsWithoutEmail()
    {
        withoutEmail = [.. Enumerable.Range(1, 37)];
        Export(Enumerable.Range(1, 40).Select(index => Creation(index <= 37 ? WithoutEmail : Customer, "PAID", NoHeader)));
    }

    [When(@"^le Collector de payments-team exporte 40 créations de commande de « ([^»]+) », dont 12 répondues avec le statut « ([^»]+) »$")]
    public void FortyCreationsOfWhichTwelveAnswer(string service, string status) =>
        traffic.Export(PaymentsTeam, service, Enumerable.Range(1, 40).Select(index => Creation(Customer, index % 10 < 3 ? status : "PAID", NoHeader)));

    [When(@"^le Collector de payments-team exporte 40 créations de commande de « orders-svc », toutes répondues avec l'en-tête « ([^»]+) »$")]
    public void FortyCreationsWithAHeader(string header) =>
        Export(Enumerable.Range(1, 40).Select(index => Creation(Customer, "PAID", new Dictionary<string, string> { [header] = "req-" + index })));

    [When(@"^le Collector de payments-team exporte une création de commande de « orders-svc » sur « /orders\?dryRun=true », dont « customer\.id » est le nombre 42 et qui envoie « customer\.vip », répondue 202$")]
    public void ACreationOutsideTheContract() =>
        Export([new ServerCall(
            "POST", "/orders", "dryRun=true", 202,
            "{\"customer\":{\"id\":42,\"email\":\"lea.durand@example.com\",\"vip\":true}}", "{\"id\":\"O-1\"}", NoHeader)]);

    [When(@"^le Collector de payments-team exporte une création de commande de « orders-svc » dont « total » vaut -5, répondue 201$")]
    public void ACreationWithANegativeTotal() =>
        Export([new ServerCall("POST", "/orders", "", 201, "{" + Customer + ",\"total\":-5}", "{\"id\":\"O-2\",\"status\":\"PAID\"}", NoHeader)]);

    [When(@"^le Collector de payments-team exporte 2 créations de commande de « orders-svc » dont « total » vaut -5, la seconde avec un « customer » qui n'est pas un objet JSON valide$")]
    public void TwoNegativeTotalsOneUnreadable() =>
        Export([
            new ServerCall("POST", "/orders", "", 201, "{" + Customer + ",\"total\":-5}", "{\"id\":\"O-2\",\"status\":\"PAID\"}", NoHeader),
            new ServerCall("POST", "/orders", "", 201, "{\"customer\":{\"id\":\"C-1042\",\"email\":\"lea.durand@example.com\",},\"total\":-5}", "{\"id\":\"O-3\",\"status\":\"PAID\"}", NoHeader),
        ]);

    [When(@"^le Collector de payments-team exporte 3 créations de panier de « basket-svc » répondues avec l'en-tête « ([^»]+) »$")]
    public void ThreeBaskets(string header) =>
        traffic.Export(PaymentsTeam, "basket-svc", Enumerable.Range(1, 3).Select(index =>
            new ServerCall("POST", "/baskets", "", 201, "{}", "{}", new Dictionary<string, string> { [header] = "B-" + index })));

    [When(@"^le Collector de payments-team exporte 3 créations de commande de « orders-svc », répondues avec les statuts « ([^»]+) », « ([^»]+) » et une valeur de 80 caractères$")]
    public void ThreeCreationsWithHiddenStatuses(string masked, string token) =>
        Export([Creation(Customer, masked, NoHeader), Creation(Customer, token, NoHeader), Creation(Customer, new string('S', 80), NoHeader)]);

    // S20_Au-delà de 5 valeurs distinctes hors enum, les appels des valeurs suivantes sont comptés comme autres
    [When(@"^le Collector de payments-team exporte \d+ créations de commande de « orders-svc », répondues tour à tour avec les statuts (.+)$")]
    public void CreationsAnsweredInTurn(string statuses) =>
        Export(Quoted(statuses).Select(status => Creation(Customer, status, NoHeader)));

    [Then(@"^il nomme les valeurs (.+), chacune dans 1 appel, et compte (\d+) appels d'autres valeurs$")]
    public void ItNamesTheValuesAndCountsTheOthers(string values, int others)
    {
        Assert.Equal(Quoted(values).Select(value => new ValueView(value, 1)), Divergence.Values);
        Assert.Equal((others, 0), (Divergence.OtherValues, Divergence.WithheldValues));
    }

    private static IEnumerable<string> Quoted(string list) => list.Split(", ").Select(item => item.Trim('«', '»', ' '));

    [When(@"^le Collector de payments-team exporte 4 créations de commande de « orders-svc » : un corps JSON tronqué, un « total » qui vaut 1e9999999999, un corps de plus de 1 Mio et une création normale$")]
    public void HostileCreations()
    {
        const string answer = "{\"id\":\"O-1\",\"status\":\"PAID\"}";
        Export([
            new ServerCall("POST", "/orders", "", 201, "{\"customer\":{\"id\":\"C-1\",\"email", answer, NoHeader),
            new ServerCall("POST", "/orders", "", 201, "{" + Customer + ",\"total\":1e9999999999}", answer, NoHeader),
            new ServerCall("POST", "/orders", "", 201, "{" + Customer + ",\"note\":\"" + new string('x', 1_100_000) + "\"}", answer, NoHeader),
            Creation(Customer, "PAID", NoHeader),
        ]);
    }

    [When(@"^le Collector de payments-team exporte une création de commande de « orders-svc » dont « customer » porte 60 propriétés non déclarées$")]
    public void ACreationWithSixtyUndeclaredProperties()
    {
        var extras = string.Join(",", Enumerable.Range(1, 60).Select(index => "\"extra" + index + "\":" + index));
        Export([new ServerCall(
            "POST", "/orders", "", 201,
            "{\"customer\":{\"id\":\"C-1042\",\"email\":\"lea.durand@example.com\"," + extras + "}}",
            "{\"id\":\"O-1\",\"status\":\"PAID\"}", NoHeader)]);
    }

    [Given(@"^Order API 1\.3 déclare aussi dans « POST /orders » « metadata », un objet (libre|fermé par additionalProperties: false|ouvert par additionalProperties: true),? (sans propriété déclarée|qui déclare « source »), et « discount », au minimum 0 sans maximum$")]
    public void OrderApiWithAnObjectAndAMinimum(string admission, string declared) =>
        ImportApi(OrderContracts.OrderApiIdentity, OrderContracts.OrderApiWithMetadataAndDiscount(Admissions[admission], declared != "sans propriété déclarée"));

    [When(@"^le Collector de payments-team exporte une création de commande de « orders-svc » dont « metadata » porte « ([^»]+) » et « ([^»]+) », répondue 201$")]
    public void ACreationWithMetadata(string first, string second) =>
        Export([new ServerCall(
            "POST", "/orders", "", 201,
            "{" + Customer + ",\"metadata\":{\"" + first + "\":\"web\",\"" + second + "\":\"mobile\"}}", "{\"id\":\"O-3\",\"status\":\"PAID\"}", NoHeader)]);

    [When(@"^le Collector de payments-team exporte une création de commande de « orders-svc » dont « discount » vaut (-?\d+), répondue 201$")]
    public void ACreationWithADiscount(int discount) =>
        Export([new ServerCall(
            "POST", "/orders", "", 201,
            "{" + Customer + ",\"discount\":" + discount.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}", "{\"id\":\"O-4\",\"status\":\"PAID\"}", NoHeader)]);

    [When(@"^Inès ouvre les écarts de payments-team$")]
    public async Task InesOpensTheDivergences() => listed = await listDivergences.HandleAsync(new ListFieldDivergencesQuery(PaymentsTeam), TestContext.Current.CancellationToken);

    [Then(@"^« ([^»]+) » d'Order API 1\.3 diverge de façon (cassante|non cassante) sur (\d+) appels observés$")]
    public void TheOperationDiverges(string operation, string impact, int calls)
    {
        var divergences = Operation(operation);
        Assert.Equal((Impacts[impact.Replace("cassante", "cassant", StringComparison.Ordinal)], calls), (divergences.Impact, divergences.Calls));
    }

    [Then(@"^l'écart « ([^»]+) » est « ([^»]+) », (cassant|non cassant), de niveau (erreur|avertissement|info), dans (\d+) appels? sur (\d+)$")]
    public void TheDivergenceIs(string place, string rule, string impact, string level, int calls, int of)
    {
        divergence = DivergenceAt(place);
        Assert.Equal(
            (rule, Impacts[impact], Levels[level], calls, of),
            (Divergence.Rule, Divergence.Impact, Divergence.Level, Divergence.Calls, Divergence.Of));
    }

    [Then(@"^il cite en preuve les traces des 3 premières créations sans « customer\.email », et (\d+) autres$")]
    public void ItCitesTheFirstThreeTraces(int others)
    {
        Assert.Equal(withoutEmail.Take(3).Select(Trace), Divergence.Evidence);
        Assert.Equal(others, Divergence.UnlistedEvidence);
    }

    [Then(@"^le contrat y déclare « customer\.email » obligatoire, de type « ([^»]+) » au format « ([^»]+) »$")]
    public void TheContractDeclaresTheField(string type, string format) =>
        Assert.Equal(new DeclaredView(true, type, format, []), Divergence.Declared);

    [Then(@"^il nomme la valeur « ([^»]+) » dans (\d+) appels$")]
    public void ItNamesTheValue(string value, int calls)
    {
        Assert.Equal([new ValueView(value, calls)], Divergence.Values);
        Assert.Equal((0, 0), (Divergence.OtherValues, Divergence.WithheldValues));
    }

    [Then(@"^le contrat y déclare « status » parmi « ([^»]+) » et « ([^»]+) »$")]
    public void TheContractDeclaresTheEnumeration(string first, string second) =>
        Assert.Equal(new DeclaredView(false, "string", "", [first, second]), Divergence.Declared);

    [Then(@"^les écarts sont classés par « ([^»]+) » selon le catalogue :$")]
    public void TheCatalogue(string algorithm, DataTable rules)
    {
        Assert.Equal(algorithm, Listed.Algorithm);
        Assert.Equal(rules.Rows.Select(row => new RuleView(row[0], row[1], row[2])), Listed.Rules);
    }

    [Then(@"^« ([^»]+) » d'Order API 1\.3 n'apparaît pas dans les écarts$")]
    public void TheOperationIsNotListed(string operation)
    {
        var operations = Api(OrderContracts.OrderApiIdentity)?.Operations.Select(listedOperation => listedOperation.Operation) ?? [];
        Assert.DoesNotContain(operation, operations);
        Assert.Equal([CreateOrder], operations);
    }

    [Then(@"^les écarts de « POST /orders » d'Order API 1\.3 sont, dans l'ordre :$")]
    public void TheDivergencesInOrder(DataTable expected) =>
        Assert.Equal(
            expected.Rows.Select(row => string.Join(" | ", row.Values)),
            Operation(CreateOrder).Divergences.Select(view => string.Join(
                " | ", Place(view), view.Rule, view.Impact, view.Level, view.Calls + " / " + view.Of)));

    [Then(@"^aucun écart d'Order API 1\.3 n'apparaît$")]
    public void NoOrderApi() => Assert.Null(Api(OrderContracts.OrderApiIdentity));

    [Then(@"^aucun écart de Legacy API 1\.0 n'apparaît$")]
    public void NoLegacyApi() => Assert.Null(Api(ApiIdentity.Of("Legacy API", "1.0")));

    [Then(@"^aucun écart de Shop API 1\.0 n'apparaît$")]
    public void NoShopApi()
    {
        Assert.Null(Api(OrderContracts.ShopApiIdentity));
        Assert.StartsWith("diff.classifier", Listed.Algorithm, StringComparison.Ordinal);
    }

    [Then(@"^les écarts de shop-team sont vides$")]
    public async Task NoDivergenceForShopTeam()
    {
        var shop = await listDivergences.HandleAsync(new ListFieldDivergencesQuery(ShopTeam), TestContext.Current.CancellationToken);
        Assert.Empty(shop.Apis);
        Assert.Equal("diff.classifier v1", shop.Algorithm);
    }

    [Then(@"^il ne nomme aucune valeur et en retient (\d+)$")]
    public void ItNamesNoValue(int withheld)
    {
        Assert.Empty(Divergence.Values);
        Assert.Equal((0, withheld), (Divergence.OtherValues, Divergence.WithheldValues));
    }

    [Then(@"^« POST /orders » d'Order API 1\.3 ne diverge pas$")]
    public void TheCreationDoesNotDiverge() =>
        Assert.Empty(Api(OrderContracts.OrderApiIdentity)?.Operations.Where(listedOperation => listedOperation.Operation == CreateOrder) ?? []);

    [Then(@"^« POST /orders » d'Order API 1\.3 compte (\d+) appels observés, dont (\d+) non lus$")]
    public void CallsAndUnreadCalls(int calls, int unread)
    {
        var divergences = Operation(CreateOrder);
        Assert.Equal((calls, unread), (divergences.Calls, divergences.UnreadCalls));
    }

    [Then(@"^« POST /orders » d'Order API 1\.3 liste (\d+) écarts « ([^»]+) » et en compte (\d+) autres$")]
    public void ListedAndUnlisted(int count, string rule, int unlisted)
    {
        var divergences = Operation(CreateOrder);
        Assert.Equal(count, divergences.Divergences.Count);
        Assert.Equal([rule], divergences.Divergences.Select(view => view.Rule).Distinct());
        Assert.Equal(unlisted, divergences.Unlisted);
    }

    [Then(@"^aucun écart n'est signalé sur « ([^»]+) »$")]
    public void NoDivergenceAt(string place)
    {
        var operations = Api(OrderContracts.OrderApiIdentity)?.Operations ?? [];
        Assert.DoesNotContain(place, operations.SelectMany(operation => operation.Divergences).Select(Place));
    }

    private void ImportApi(ApiIdentity api, RestContract contract)
    {
        var artifact = api.Name.Value + "-" + api.Version.Value + ".yaml";
        sources.ImportApi(api, artifact, "contrat " + api.DisplayName(), new ContractOutline(
            api, new OutlineBody(new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        contractReader.Prepare(artifact, contract);
    }

    private void Export(IEnumerable<ServerCall> calls) => traffic.Export(PaymentsTeam, "orders-svc", calls);

    private static ServerCall Creation(string customer, string answered, IReadOnlyDictionary<string, string> headers) =>
        new("POST", "/orders", "", 201, "{" + customer + "}", "{\"id\":\"O-1\",\"status\":\"" + answered + "\"}", headers);

    private ApiDivergences? Api(ApiIdentity api) =>
        Listed.Apis.FirstOrDefault(listedApi => listedApi.ApiName == api.Name.Value && listedApi.ApiVersion == api.Version.Value);

    private OperationDivergences Operation(string operation) =>
        Api(OrderContracts.OrderApiIdentity)?.Operations.FirstOrDefault(listedOperation => listedOperation.Operation == operation)
            ?? throw new Xunit.Sdk.XunitException("no divergence of " + operation + " in " + Listed);

    private DivergenceView DivergenceAt(string place) =>
        Assert.Single(Operation(CreateOrder).Divergences, view => Place(view) == place);

    /// <summary>
    /// The place as the screen writes it: « request · customer.email », « 201 · status », « 201 · header x-request-id »,
    /// « request · query dryRun », « 202 ».
    /// </summary>
    private static string Place(DivergenceView view)
    {
        if (view.Location == "status")
        {
            return view.Part;
        }
        var field = view.Location == "body" ? view.Field : view.Location + " " + view.Field;
        return view.Part + " · " + field;
    }

    /// <summary>A team without <c>.foundry/mappings.yaml</c>.</summary>
    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Traffic(teamSpaceId));

        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => new([]);
    }
}
