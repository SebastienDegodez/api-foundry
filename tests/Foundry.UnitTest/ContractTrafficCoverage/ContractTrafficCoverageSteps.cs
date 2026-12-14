using Foundry.UnitTest.TeamSpace;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Design;
// Bindings of contract-traffic-coverage.feature: the Collector's exports are kept in the in-memory CoverageTraffic as the
// OTLP reception keeps them, each at the time it was received; the scenarios enter through Test design's
// MeasureContractCoverageUseCase, wired to the binding of each flow (TrafficFlows), the path patterns (PathPatternCatalog) and
// Traffic observation's published queries as the composition root wires them. Microcks and the repositories are the
// in-memory CorrectionSources; no person decided any path pattern.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;
using Reqnroll;
using static Foundry.Application.Design.ContractCoverageViewModel;
using ContractReferences = Foundry.Domain.Contract.ContractReferences;

namespace Foundry.UnitTest.ContractTrafficCoverage;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractTrafficCoverageSteps
{
    private const string Get = "GET";
    private const string File = "openapi.yaml";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly string[] OrderOperations = ["GET /orders", "GET /orders/{orderId}", "DELETE /orders/{orderId}"];

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly CoverageTraffic traffic = new();
    private readonly CoverageServers servers = new();
    private readonly MeasureContractCoverageUseCase coverage;

    public ContractTrafficCoverageSteps()
    {
        var observedExchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        var teamContracts = new TeamContractSourcesReader(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
            sources,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(sources)),
            sources,
            sources,
            sources);
        var decisions = new NoPathDecisions();
        var divergences = new TrafficDesignSourceReader(
            teamContracts, contractReader, sources, new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new NoTrafficMappings())),
            observedExchanges, decisions);
        coverage = new MeasureContractCoverageUseCase(new ContractCoverageSourceReader(
            divergences,
            new PathPatternSourceReader(teamContracts, contractReader, observedExchanges, new TeamDictionaryFiles(new TeamSpaceSettings(new NoDictionaries(), new NoTeamAiChoices()))),
            new TrafficObservationWindows(new TrafficObservations(traffic, traffic, traffic)),
            servers));
    }

    [Given(@"^Order API 1\.3, commune, importée dans Microcks avec « GET /orders » qui déclare le paramètre « status », « GET /orders/\{orderId\} » et « DELETE /orders/\{orderId\} »$")]
    public void OrderApiInMicrocks() =>
        ImportApi(ApiIdentity.Of("Order API", "1.3"), OrderApi(["status"]));

    [Given(@"^Shop API 1\.0, avec « GET /baskets/\{basketId\} », importée dans Microcks depuis le dépôt shop/shop-api, lié par l'administrateur à shop-team$")]
    public void ShopApiOfShopTeam()
    {
        var api = ApiIdentity.Of("Shop API", "1.0");
        ImportApi(api, [new("GET /baskets/{basketId}", ["basketId"])]);
        sources.ImportFrom(api, new RepositoryName(Forge.GitHub, "shop/shop-api"));
        sources.Bind(new TeamSpaceId("shop-team"), new RepositoryScope(Forge.GitHub, "shop/*"));
    }

    [Given(@"^la copie « openapi\.yaml » de Order API 1\.3 dans le dépôt payments/order-api de payments-team, où « GET /orders » déclare aussi le paramètre « size »$")]
    public void OrderApiInTheRepository()
    {
        var api = ApiIdentity.Of("Order API", "1.3");
        var repository = new RepositoryName(Forge.GitHub, "payments/order-api");
        sources.ImportFrom(api, repository);
        sources.SetUp(PaymentsTeam, new TeamSetup(
            new ContractSource(repository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Named("zip"), null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, repository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, repository.Value, "main", File), "dépôt " + api.DisplayName(), Outline(api));
        contractReader.Prepare(File, CoverageContracts.Contract(api, OrderApi(["status", "size"])));
    }

    [Given(@"^Order API 1\.3 qui déclare la clé d'API « ([^»]+) » dans la requête$")]
    public void OrderApiDeclaresAQueryKey(string name) => servers.DeclareQueryKey("Order API-1.3.yaml", name.Trim());

    [Given(@"^la lecture des clés d'API de Order API 1\.3 qui échoue$")]
    public void TheQueryKeysOfOrderApiCannotBeRead() => servers.FailOn("Order API-1.3.yaml");

    [Given(@"^Payment API 2\.1, commune, importée dans Microcks avec « GET /payments »$")]
    public void PaymentApiInMicrocks() => ImportApi(ApiIdentity.Of("Payment API", "2.1"), [new("GET /payments", [])]);

    [Given(@"^Order API 1\.3 qui déclare aussi (\d+) opérations « GET /reports/<mot> »$")]
    public void OrderApiDeclaresMoreOperations(int count) =>
        contractReader.Prepare(
            "Order API-1.3.yaml",
            CoverageContracts.Contract(
                ApiIdentity.Of("Order API", "1.3"),
                [.. OrderApi(["status"]), .. Enumerable.Range(0, count).Select(index => new KeyValuePair<string, string[]>("GET /reports/" + Word(index), []))]));

    [Given(@"^(\d+) autres API communes importées dans Microcks, chacune avec « GET /items »$")]
    public void OtherCommonApis(int count)
    {
        foreach (var index in Enumerable.Range(1, count))
        {
            ImportApi(ApiIdentity.Of("Item API " + index, "1.0"), [new("GET /items", [])]);
        }
    }

    [Given(@"^le Collector de payments-team qui a exporté il y a (\d+) jours (\d+) appels? « (\w+) ([^»]+) » du service « ([^»]+) »$")]
    public void AnOldExport(int days, int count, string method, string path, string service) =>
        Export(service, count, method, path, null, TimeSpan.FromDays(days));

    // The step ends with an optional group « avec la requête … »; Reqnroll passes no argument for a group that did not take
    // part, so the expression is bound twice, without and with the query.
    [When(@"^le Collector de payments-team exporte (\d+) appels? « (\w+) ([^»]+) » du service « ([^»]+) »$")]
    public void AnExport(int count, string method, string path, string service) =>
        Export(service, count, method, path, null, TimeSpan.Zero);

    [When(@"^le Collector de payments-team exporte (\d+) appels? « (\w+) ([^»]+) » avec la requête « ([^»]+) » du service « ([^»]+) »$")]
    public void AnExportWithAQuery(int count, string method, string path, string query, string service) =>
        Export(service, count, method, path, query, TimeSpan.Zero);

    [When(@"^payments-team importe un fichier HAR de (\d+) appels « (\w+) ([^»]+) » et (\d+) appels « (\w+) ([^»]+) »$")]
    public void AHarImport(int first, string firstMethod, string firstPath, int second, string secondMethod, string secondPath) =>
        traffic.ImportHar(
            PaymentsTeam,
            [
                .. Enumerable.Repeat(new CoverageTraffic.Call(firstMethod, firstPath.Trim(), null), first),
                .. Enumerable.Repeat(new CoverageTraffic.Call(secondMethod, secondPath.Trim(), null), second),
            ]);

    [Then(@"^la couverture de Order API 1\.3 compte (\d+) appels, ceux dont le chemin correspond à une opération$")]
    public async Task OnlyTheMatchedHarCallsCount(int calls) => Assert.Equal(calls, (await OrderApiCoverage()).Calls);

    [When(@"^le Collector de payments-team exporte (\d+) appels? « (\w+) ([^»]+) » sans service\.name$")]
    public void AnUnnamedExport(int count, string method, string path) =>
        Export(string.Empty, count, method, path, null, TimeSpan.Zero);

    [When(@"^le Collector de payments-team exporte (\d+) appels? « (\w+) ([^»]+) » avec la requête « ([^»]+) » sans service\.name$")]
    public void AnUnnamedExportWithAQuery(int count, string method, string path, string query) =>
        Export(string.Empty, count, method, path, query, TimeSpan.Zero);

    [When(@"^le Collector de payments-team exporte 1 appel à chacun des (\d+) chemins « GET /reports/<mot> » du service « ([^»]+) »$")]
    public void ManyUndocumentedPaths(int count, string service) =>
        traffic.Export(
            PaymentsTeam,
            service.Trim(),
            Enumerable.Range(0, count).Select(index => new CoverageTraffic.Call(Get, "/reports/" + Word(index), null)),
            TimeSpan.Zero);

    [When(@"^le Collector de payments-team exporte (\d+) appels « GET /reports/<mot> » dont le mot fait (\d+) lettres, du service « ([^»]+) »$")]
    public void CallsWithALongSegment(int count, int letters, string service) =>
        Export(service, count, Get, "/reports/" + string.Concat(Enumerable.Range(0, letters).Select(index => (char)('a' + (index % 26)))), null, TimeSpan.Zero);

    [When(@"^le Collector de payments-team exporte 1 appel « GET /orders » dont la requête porte (\d+) noms différents du service « ([^»]+) »$")]
    public void ManyQueryNames(int count, string service) =>
        Export(service, 1, Get, "/orders", string.Join('&', Enumerable.Range(0, count).Select(index => "filter" + Word(index) + "=1")), TimeSpan.Zero);

    [When(@"^le Collector de payments-team exporte (\d+) appels « GET /orders » dont chaque requête porte (\d+) noms différents du service « ([^»]+) »$")]
    public void ManyCallsOfManyQueryNames(int calls, int names, string service) =>
        traffic.Export(
            PaymentsTeam,
            service.Trim(),
            Enumerable.Range(0, calls).Select(call => new CoverageTraffic.Call(
                Get, "/orders", string.Join('&', Enumerable.Range(call * names, names).Select(index => "filter" + Word(index) + "=1")))),
            TimeSpan.Zero);

    [Then(@"^la couverture de Order API 1\.3 liste le paramètre « ([^»]+) » de « ([^»]+) », non documenté, dans (\d+) appels? sur (\d+)$")]
    public async Task TheParameterIsListed(string name, string operation, int calls, int of)
    {
        var parameters = (await OrderApiCoverage()).Parameters;
        Assert.Contains(new UndocumentedParameterView(operation.Trim(), name.Trim(), calls, of), parameters);
    }

    [Then(@"^la couverture de Order API 1\.3 ne liste aucun autre paramètre$")]
    public async Task NoOtherParameter() => Assert.Single((await OrderApiCoverage()).Parameters);

    [Then(@"^la couverture de Order API 1\.3 liste l'opération « (\w+) ([^»]+) », non documentée, appelée (\d+) fois, avec l'action « proposer l'ajout » et le paramètre de chemin « ([^»]+) »$")]
    public async Task TheOperationIsListed(string method, string pattern, int calls, string parameter) =>
        Assert.Equal(
            [new UndocumentedOperationView(method, pattern.Trim(), "proposed", [parameter.Trim()], calls, "200", ProposeAddition)],
            (await OrderApiCoverage()).Undocumented);

    [Then(@"^la couverture de Order API 1\.3 affiche « ([^»]+) » non observée depuis (\d+) jours, sans alerte$")]
    public async Task TheOperationIsNotObserved(string operation, int days)
    {
        var measured = await Measure(PaymentsTeam);
        Assert.Equal([days, days * 24L], new[] { measured.WindowDays, measured.WindowHours });
        Assert.Contains(new UnobservedView(operation.Trim(), NotReported), Api(measured, "Order API", "1.3").Unobserved);
    }

    [Then(@"^la couverture de Order API 1\.3 n'affiche pas « ([^»]+) » non observée$")]
    public async Task TheOperationIsObserved(string operation)
    {
        var api = await OrderApiCoverage();
        Assert.NotEmpty(api.Unobserved);
        Assert.DoesNotContain(operation.Trim(), api.Unobserved.Select(view => view.Operation));
    }

    [Then(@"^la couverture de Order API 1\.3 n'a observé aucun appel, sur une fenêtre vide, sans alerte$")]
    public async Task NoCallOverAnEmptyWindow()
    {
        var measured = await Measure(PaymentsTeam);
        var api = Api(measured, "Order API", "1.3");
        Assert.Equal([0L, 0L, 0L], new[] { measured.WindowDays, measured.WindowHours, api.Calls });
        Assert.Equal(Unobserved(OrderOperations), api.Unobserved);
    }

    [Then(@"^la couverture de Order API 1\.3 n'a observé aucun appel, sans alerte$")]
    public async Task NoCall()
    {
        var api = await OrderApiCoverage();
        Assert.Equal(0, api.Calls);
        Assert.Equal(Unobserved(OrderOperations), api.Unobserved);
    }

    [Then(@"^la couverture de Order API 1\.3 dit qu'elle n'a pas pu être mesurée, sans rien lister d'autre$")]
    public async Task OrderApiIsUnmeasured()
    {
        var api = await OrderApiCoverage();
        Assert.Equal(0, api.Calls);
        Assert.Empty(api.Unobserved);
        Assert.Empty(api.Undocumented);
        Assert.Empty(api.Parameters);
        Assert.Equal([new OmittedView(Unmeasured, 1)], api.Omitted);
    }

    [Then(@"^la couverture de Order API 1\.3 compte (\d+) appels implicites jamais listés$")]
    public async Task ImplicitCalls(int count) => Assert.Equal([new OmittedView("implicit-call", count)], (await OrderApiCoverage()).Omitted);

    [Then(@"^la couverture de Order API 1\.3 ne liste aucune opération ni aucun paramètre non documentés$")]
    public async Task NothingUndocumented()
    {
        var api = await OrderApiCoverage();
        Assert.Empty(api.Undocumented);
        Assert.Empty(api.Parameters);
        Assert.Empty(api.Omitted);
    }

    [Then(@"^la couverture de Order API 1\.3 ne liste aucune opération non documentée$")]
    public async Task NoUndocumentedOperation() => Assert.Empty((await OrderApiCoverage()).Undocumented);

    [Then(@"^la couverture de Order API 1\.3 liste (\d+) opérations non documentées et compte (\d+) appels d'opérations jamais listées$")]
    public async Task WithheldOperations(int listed, int withheld)
    {
        var api = await OrderApiCoverage();
        Assert.Equal(listed, api.Undocumented.Count);
        Assert.Equal(withheld == 0 ? [] : [new OmittedView("withheld-operation", withheld)], api.Omitted);
    }

    [Then(@"^la couverture de Order API 1\.3 compte (\d+) noms de paramètre jamais listés$")]
    public async Task WithheldNames(int count) => Assert.Equal([new OmittedView("withheld-parameter", count)], (await OrderApiCoverage()).Omitted);

    [Then(@"^la couverture de Order API 1\.3 liste (\d+) opérations non documentées et compte (\d+) appels non listés$")]
    public async Task TheUndocumentedOperationsAreBounded(int listed, int unlisted)
    {
        var api = await OrderApiCoverage();
        Assert.Equal(listed, api.Undocumented.Count);
        Assert.Equal([new OmittedView("undocumented-call", unlisted)], api.Omitted);
    }

    [Then(@"^la couverture de Order API 1\.3 liste (\d+) paramètres non documentés et compte (\d+) noms non lus$")]
    public async Task TheQueryNamesAreBounded(int listed, int unread)
    {
        var api = await OrderApiCoverage();
        Assert.Equal(listed, api.Parameters.Count);
        Assert.Equal([new OmittedView("query-name", unread)], api.Omitted);
    }

    [Then(@"^la couverture de Order API 1\.3 affiche (\d+) opérations non observées et compte (\d+) opérations non observées non listées$")]
    public async Task TheUnobservedOperationsAreBounded(int listed, int unlisted)
    {
        var api = await OrderApiCoverage();
        Assert.Equal(listed, api.Unobserved.Count);
        Assert.Equal([new OmittedView("unobserved", unlisted)], api.Omitted);
    }

    [Then(@"^la couverture de Order API 1\.3 liste (\d+) paramètres non documentés et compte (\d+) usages de paramètre non listés$")]
    public async Task TheParametersAreBounded(int listed, int unlisted)
    {
        var api = await OrderApiCoverage();
        Assert.Equal(listed, api.Parameters.Count);
        Assert.Equal([new OmittedView("parameter", unlisted)], api.Omitted);
    }

    [Then(@"^la couverture de payments-team mesure (\d+) contrats et compte (\d+) contrats non mesurés$")]
    public async Task TheCoverageMeasuresAtMost(int measured, int leftOut)
    {
        var read = await Measure(PaymentsTeam);
        Assert.Equal([measured, leftOut], new[] { read.Apis.Count, read.ApisLeftOut });
    }

    [Then(@"^la couverture de payments-team mesure Order API 1\.3 une seule fois, depuis le dépôt$")]
    public async Task OrderApiIsMeasuredOnceFromItsRepository() =>
        Assert.Equal(["git"], (await Measure(PaymentsTeam)).Apis.Where(api => api.ApiName == "Order API").Select(api => api.Source));

    [Then(@"^la couverture de payments-team ne mesure pas Shop API 1\.0$")]
    public async Task ShopApiIsNotMeasured() =>
        Assert.Equal(["Order API 1.3"], (await Measure(PaymentsTeam)).Apis.Select(api => api.ApiName + " " + api.ApiVersion));

    [Then(@"^la couverture de shop-team affiche les 3 opérations de Order API 1\.3 non observées et ne liste aucune opération non documentée$")]
    public async Task AnotherTeamSpaceReadsNoneOfThisTraffic()
    {
        var api = Api(await Measure(new TeamSpaceId("shop-team")), "Order API", "1.3");
        Assert.Equal(Unobserved(OrderOperations), api.Unobserved);
        Assert.Empty(api.Undocumented);
    }

    private void Export(string service, int count, string method, string path, string? query, TimeSpan ago) =>
        traffic.Export(
            PaymentsTeam,
            service.Trim(),
            Enumerable.Repeat(new CoverageTraffic.Call(method, path.Trim(), query is null ? null : query.Trim()), count),
            ago);

    private async Task<ApiCoverage> OrderApiCoverage() => Api(await Measure(PaymentsTeam), "Order API", "1.3");

    private async Task<ContractCoverageViewModel> Measure(TeamSpaceId teamSpaceId) => await coverage.HandleAsync(new MeasureContractCoverageQuery(teamSpaceId), TestContext.Current.CancellationToken);

    private static ApiCoverage Api(ContractCoverageViewModel measured, string name, string version) =>
        measured.Apis.FirstOrDefault(api => api.ApiName == name && api.ApiVersion == version)
            ?? throw new Xunit.Sdk.XunitException(name + " " + version + " is not among " + string.Join(", ", measured.Apis));

    private static ValueList<UnobservedView> Unobserved(IEnumerable<string> operations) =>
        [.. operations.Select(operation => new UnobservedView(operation, NotReported))];

    /// <summary>A word of letters only, never a value: <c>aa</c>, <c>ab</c>…</summary>
    private static string Word(int index) => string.Concat((char)('a' + (index / 26)), (char)('a' + (index % 26)));

    private static KeyValuePair<string, string[]>[] OrderApi(string[] listParameters) =>
        [new("GET /orders", listParameters), new("GET /orders/{orderId}", ["orderId"]), new("DELETE /orders/{orderId}", ["orderId"])];

    private void ImportApi(ApiIdentity api, KeyValuePair<string, string[]>[] operations)
    {
        var artifact = api.Name.Value + "-" + api.Version.Value + ".yaml";
        sources.ImportApi(api, artifact, "contrat " + api.DisplayName(), Outline(api));
        contractReader.Prepare(artifact, CoverageContracts.Contract(api, operations));
    }

    private static ContractOutline Outline(ApiIdentity api) =>
        new(api, new OutlineBody(new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([]))));

    /// <summary>A team without <c>.foundry/mappings.yaml</c>.</summary>
    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Traffic(teamSpaceId));

        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => new([]);
    }
}
