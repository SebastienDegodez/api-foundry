using Foundry.UnitTest.TeamSpace;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Design;
// Bindings of contract-from-traffic.feature: the Collector's exports are kept in the in-memory OrdersTraffic as the OTLP
// reception keeps them; the scenarios enter through Test design's ConsolidateTrafficContractUseCase and
// ConfirmPathPatternUseCase, and Proposal and decision's PreviewTrafficContractUseCase and DownloadTrafficContractUseCase,
// wired as the composition root wires them. Microcks is the in-memory CorrectionSources; the document is written by the
// real YamlGeneratedDocuments and read back by FlatYaml; the format checks pass (ScriptedDeliveryChecks), the domain's own
// checks run on the document.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.GeneratedDocuments;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.PathPatternDecisions;
using Reqnroll;
using static Foundry.Application.Shared.Design.ConsolidatedContractViewModel;
using static Foundry.UnitTest.ContractFromTraffic.OrdersTraffic;
using ContractReferences = Foundry.Domain.Contract.ContractReferences;

namespace Foundry.UnitTest.ContractFromTraffic;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ContractFromTrafficSteps
{
    private const string RequestSchema = "paths > /orders > post > requestBody > content > application/json > schema";
    private const string Password = "Sup3rS3cret!";
    private const string Token = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJrYXJpbSJ9.c2lnbmF0dXJlLXZhbHVl";
    private const string Key = "AKIAIOSFODNN7EXAMPLE";

    private static readonly TeamSpaceId OrdersTeam = new("orders-team");
    private static readonly Decider Karim = new("karim");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly OrdersTraffic traffic = new();
    private readonly InMemoryPathDecisions decisions = new();
    private readonly ConfirmPathPatternUseCase confirm;
    private readonly ConsolidateTrafficContractUseCase consolidate;
    private readonly PreviewTrafficContractUseCase preview;
    private readonly DownloadTrafficContractUseCase download;

    private ConsolidatedContractViewModel? consolidated;
    private TrafficContractPreview? previewed;
    private TrafficContractFile? downloaded;
    private Exception? refusal;

    public ContractFromTrafficSteps()
    {
        var observedExchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        var teamContracts = new TeamContractSourcesReader(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
            sources,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(sources)),
            sources,
            sources,
            sources);
        var patterns = new PathPatternSourceReader(teamContracts, contractReader, observedExchanges, new TeamDictionaryFiles(new TeamSpaceSettings(decisions, new NoTeamAiChoices())));
        confirm = new ConfirmPathPatternUseCase(patterns, decisions, decisions);
        consolidate = new ConsolidateTrafficContractUseCase(
            new TrafficDesignSourceReader(
                teamContracts,
                contractReader,
                sources,
                new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new NoTrafficMappings())),
                observedExchanges,
                decisions),
            patterns,
            new YamlGeneratedDocuments());
        var checks = new ScriptedDeliveryChecks();
        var proposedContracts = new InMemoryProposedContractStore();
        preview = new PreviewTrafficContractUseCase(consolidate, checks, proposedContracts, new FixedDecisionClock());
        download = new DownloadTrafficContractUseCase(proposedContracts, checks, consolidate);
    }

    [Given(@"^Order API 1\.3, avec « POST /orders », importée dans Microcks avec le label « foundry-service-name=orders-svc »$")]
    public void OrderApiLabelled()
    {
        sources.ImportApi(OrderApi, "Order API-1.3.yaml", "contrat Order API 1.3", new ContractOutline(OrderApi, new OutlineBody(
            new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        contractReader.Prepare("Order API-1.3.yaml", ContractMother.RestContract(OrderApi.DisplayName(), [new OperationKey("POST /orders")]));
        sources.Label(OrderApi, "foundry-service-name=orders-svc");
    }

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », chacune avec customer\.id, dont (\d+) avec customer\.email$")]
    public void OrdersWithEmails(int count, string service, int withEmail) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index, index < withEmail
            ? "{\"customer\":{\"id\":\"C-" + index + "\",\"email\":\"client" + index + "@example.com\"},\"quantity\":2}"
            : "{\"customer\":{\"id\":\"C-" + index + "\"},\"quantity\":2}")));

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », dont (\d+) avec une quantity en nombre et (\d+) en texte$")]
    public void OrdersWithQuantities(int count, string service, int numbers, int texts) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index,
            "{\"customer\":{\"id\":\"C-" + index + "\"},\"quantity\":" + (index < numbers ? (index % 5 + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) : "\"deux\"") + "}")));

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », dont (\d+) avec un amount en nombre et (\d+) avec un amount masqué « \*\*\* »$")]
    public void OrdersWithMaskedAmounts(int count, string service, int numbers, int masked) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index,
            "{\"customer\":{\"id\":\"C-" + index + "\"},\"amount\":" + (index < numbers ? "12.5" : "\"***\"") + "}")));

    [Given(@"^le Collector de orders-team qui exporte aussi des créations hostiles de « (\S+) » : un corps tronqué, le nombre « 1e99999999999 », 200 tableaux imbriqués, un mot de passe, un jeton JWT et la clé « api_key » en requête$")]
    public void HostileOrders(string service) =>
        traffic.Export(OrdersTeam, service,
        [
            Created(90, "{\"customer\":{\"id\":\"C-90\""),
            Created(91, "{\"quantity\":1e99999999999}"),
            Created(92, "{\"deep\":" + new string('[', 200) + new string(']', 200) + "}"),
            Created(93, "{\"password\":\"" + Password + "\"}"),
            Created(94, "{\"token\":\"" + Token + "\"}").WithQuery("api_key=" + Key + "&page=2"),
        ]);

    [Given(@"^le Collector de shop-team qui exporte (\d+) créations « POST /orders » du service « (\S+) »$")]
    public void ShopTeamOrders(int count, string service) =>
        traffic.Export(new TeamSpaceId("shop-team"), service, Enumerable.Range(0, count).Select(index => Created(index, "{\"basket\":\"B-" + index + "\"}")));

    [Given(@"^le Collector de orders-team qui exporte les lectures « GET (\S+) », « GET (\S+) » et « GET (\S+) » du service « (\S+) »$")]
    public void Reads(string first, string second, string third, string service) =>
        traffic.Export(OrdersTeam, service, [Read(first), Read(second), Read(third)]);

    [Given(@"^Karim qui confirme le motif « (\S+) »$")]
    public async Task KarimConfirms(string pattern) => await confirm.HandleAsync(new ConfirmPathPatternCommand(OrdersTeam, new PathPatternId(pattern), Karim), TestContext.Current.CancellationToken);

    [Given(@"^Karim qui confirme les motifs « (\S+) » et « (\S+) »$")]
    public async Task KarimConfirmsBoth(string first, string second)
    {
        await KarimConfirms(first);
        await KarimConfirms(second);
    }

    [When(@"^Karim demande la consolidation du flux « (\S+) »$")]
    public async Task KarimConsolidates(string flow)
    {
        var query = new ConsolidateTrafficContractQuery(OrdersTeam, flow);
        consolidated = await AttemptAsync(() => consolidate.ConsolidateAsync(query, TestContext.Current.CancellationToken));
        var refusedAsynchronously = refusal;
        var synchronous = Attempt(() => consolidate.Consolidate(query));
        Assert.Equal(synchronous, consolidated);
        Assert.Equal(refusal?.GetType(), refusedAsynchronously?.GetType());
        refusal = refusedAsynchronously;
    }

    [When(@"^Karim télécharge l'OpenAPI du flux « (\S+) » sans l'avoir prévisualisé$")]
    public async Task KarimDownloadsUnpreviewed(string flow) =>
        downloaded = await AttemptAsync(() => download.DownloadAsync(new DownloadTrafficContractQuery(OrdersTeam, flow, string.Empty), TestContext.Current.CancellationToken));

    [When(@"^Karim prévisualise l'OpenAPI du flux « (\S+) »$")]
    public async Task KarimPreviews(string flow) =>
        previewed = await AttemptAsync(() => preview.PreviewAsync(new PreviewTrafficContractQuery(OrdersTeam, flow), TestContext.Current.CancellationToken));

    [When(@"^Karim télécharge l'OpenAPI qu'il a prévisualisé$")]
    public async Task KarimDownloadsPreviewed() =>
        downloaded = await AttemptAsync(() => download.DownloadAsync(new DownloadTrafficContractQuery(OrdersTeam, previewed!.Contract.Flow, previewed.Digest), TestContext.Current.CancellationToken));

    [When(@"^Karim télécharge l'OpenAPI du flux « (\S+) » après l'avoir prévisualisé$")]
    public async Task KarimPreviewsThenDownloads(string flow)
    {
        await KarimPreviews(flow);
        if (refusal is null)
        {
            await KarimDownloadsPreviewed();
        }
    }

    [When(@"^le Collector de orders-team exporte ensuite (\d+) créations « POST /orders » de « (\S+) » sans customer$")]
    public void LaterOrders(int count, string service) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(100 + index, "{\"quantity\":2}")));

    [When(@"^la mémoire de trafic de orders-team, pleine, oublie la réception des 40 premières créations$")]
    public void LogForgets() => traffic.ForgetOldest(OrdersTeam, 1);

    [Then(@"^le champ « (\S+) » du corps de requête de « POST /orders » est obligatoire, présent (\d+) fois sur (\d+)$")]
    public void RequiredField(string path, int present, int of)
    {
        var field = RequestField(path);
        Assert.True(field.Required, path + " should be required: " + field);
        Assert.Equal((present, of), (field.Present, field.Of));
    }

    [Then(@"^le champ « (\S+) » du corps de requête de « POST /orders » est facultatif, présent (\d+) fois sur (\d+)$")]
    public void OptionalField(string path, int present, int of)
    {
        var field = RequestField(path);
        Assert.False(field.Required, path + " should be optional: " + field);
        Assert.Equal((present, of), (field.Present, field.Of));
    }

    [Then(@"^l'OpenAPI proposé exige « (\S+) » et non « (\S+) » dans le customer de la requête de « POST /orders »$")]
    public void CustomerRequires(string required, string optional)
    {
        var customer = RequestSchema + " > properties > customer";
        Assert.Equal([customer + " > required[0]: " + required], Document().Where(line => line.StartsWith(customer + " > required[", StringComparison.Ordinal)));
        Assert.Contains(customer + " > properties > " + optional + " > type: string", Document());
    }

    [Then(@"^le champ « (\S+) » du corps de requête de « POST /orders » est en conflit : integer (\d+) fois sur (\d+), string (\d+) fois sur (\d+)$")]
    public void ConflictingField(string path, int numbers, int of, int texts, int sameOf)
    {
        var field = RequestField(path);
        Assert.True(field.Conflict, path + " should conflict: " + field);
        Assert.Equal([new TypeCountView("integer", numbers), new TypeCountView("string", texts)], field.Types);
        Assert.Equal((of, sameOf), (field.Of, field.Present));
    }

    [Then(@"^l'OpenAPI proposé ne donne aucun type à « (\S+) » et signale le conflit integer (\d+), string (\d+)$")]
    public void ConflictInDocument(string name, int numbers, int texts)
    {
        var at = RequestSchema + " > properties > " + name;
        Assert.Equal(
            [
                at + " > x-foundry-type-conflict[0] > type: integer",
                at + " > x-foundry-type-conflict[0] > count: " + numbers,
                at + " > x-foundry-type-conflict[1] > type: string",
                at + " > x-foundry-type-conflict[1] > count: " + texts,
            ],
            Under(at));
    }

    [Then(@"^l'OpenAPI 3\.1 proposé a exactement les chemins « (\S+) » et « (\S+) »$")]
    public void DocumentPaths(string first, string second)
    {
        Assert.Equal("openapi: 3.1.0", Document()[0]);
        Assert.Equal([first, second], FlatYaml.Paths(Consolidated().Document));
    }

    [Then(@"^l'OpenAPI 3\.1 proposé a exactement le chemin « (\S+) »$")]
    public void DocumentPath(string path) => Assert.Equal([path], FlatYaml.Paths(Consolidated().Document));

    [Then(@"^« GET (\S+) » a le paramètre de chemin obligatoire « (\S+) »$")]
    public void PathParameter(string path, string name)
    {
        var at = "paths > " + path + " > get > parameters[0]";
        Assert.Equal([at + " > name: " + name, at + " > in: path", at + " > required: true", at + " > schema > type: string"], Under(at));
    }

    [Then(@"^« GET (\S+) » compte (\d+) appels et « GET (\S+) » (\d+) appel$")]
    public void CallsOf(string first, int firstCalls, string second, int secondCalls) =>
        Assert.Equal((firstCalls, secondCalls), (Operation("GET", first).Calls, Operation("GET", second).Calls));

    [Then(@"^« POST (\S+) » compte (\d+) appels$")]
    public void PostCalls(string path, int calls) => Assert.Equal(calls, Operation("POST", path).Calls);

    [Then(@"^le motif « GET (\S+) » est à confirmer, avec (\d+) appels$")]
    public void ToConfirm(string pattern, int calls) =>
        Assert.Equal([new PatternToConfirmView("GET", pattern, calls)], Consolidated().ToConfirm);

    [Then(@"^le téléchargement est refusé : l'OpenAPI de « (\S+) » n'est plus celui prévisualisé$")]
    public void Outdated(string flow) => Assert.Equal(flow, Assert.IsType<TrafficContractOutdatedException>(refusal).Flow);

    [Then(@"^le téléchargement est refusé : l'OpenAPI de « (\S+) » n'a encore aucune opération$")]
    public void Empty(string flow) => Assert.Equal(flow, Assert.IsType<TrafficContractEmptyException>(refusal).Flow);

    [Then(@"^la prévisualisation montre le fichier « (\S+) » et le contrôle « (\S+) » réussi$")]
    public void PreviewShows(string file, string check)
    {
        var shown = Previewed();
        Assert.Equal(file, shown.File);
        Assert.Equal(64, shown.Digest.Length);
        Assert.True(shown.Checks.Deliverable, shown.Checks.ToString());
        Assert.Equal(["passed"], shown.Checks.Checks.Where(verdict => verdict.Check == check).Select(verdict => verdict.Outcome));
        Assert.Contains(FlatYaml.Lines(shown.Contract.Document), line => line.StartsWith("paths > /orders > post > ", StringComparison.Ordinal));
    }

    [Then(@"^le fichier téléchargé est « (\S+) » et son contenu est le document prévisualisé$")]
    public void DownloadedFile(string name)
    {
        Assert.Null(refusal);
        Assert.Equal((name, Previewed().Contract.Document), (downloaded!.Name, downloaded.Content));
    }

    [Then(@"^le document prévisualisé ne rend plus « customer » obligatoire$")]
    public void CustomerNoLongerRequired() =>
        Assert.Equal(
            [RequestSchema + " > required[0]: quantity"],
            FlatYaml.Lines(Previewed().Contract.Document).Where(line => line.StartsWith(RequestSchema + " > required[", StringComparison.Ordinal)));

    [Then(@"^le fichier téléchargé n'a que le chemin « (\S+) »$")]
    public void DownloadedPaths(string path)
    {
        Assert.Null(refusal);
        Assert.Equal([path], FlatYaml.Paths(downloaded!.Content));
    }

    [Then(@"^la consolidation est refusée : « (\S+) » est rattaché à Order API 1\.3$")]
    public void Bound(string flow)
    {
        var bound = Assert.IsType<TrafficFlowBoundException>(refusal);
        Assert.Equal((flow, OrderApi), (bound.Flow, bound.Api));
    }

    [Then(@"^la consolidation est refusée : orders-team n'a aucun trafic de « (\S+) »$")]
    public void NotFound(string flow) => Assert.Equal(flow, Assert.IsType<TrafficFlowNotFoundException>(refusal).Flow);

    [Then(@"^le champ « (\S+) » du corps de requête de « POST /orders » est obligatoire, présent (\d+) fois sur (\d+), de type number sans conflit$")]
    public void RequiredNumber(string path, int present, int of)
    {
        RequiredField(path, present, of);
        var field = RequestField(path);
        Assert.False(field.Conflict, field.ToString());
        Assert.Equal([new TypeCountView("number", present - 2)], field.Types);
        Assert.Contains(RequestSchema + " > properties > " + path + " > type: number", Document());
    }

    [Then(@"^l'OpenAPI proposé ne contient aucune valeur observée$")]
    public void NoObservedValue()
    {
        var document = Consolidated().Document;
        Assert.False(string.IsNullOrWhiteSpace(document));
        Assert.All(["12.5", "***", "C-7", "O-7"], value => Assert.DoesNotContain(value, document, StringComparison.Ordinal));
    }

    [Then(@"^l'OpenAPI proposé n'a pas de paramètre « (\S+) » et ne contient ni le mot de passe, ni le jeton, ni la clé$")]
    public void NoSecret(string parameter)
    {
        var document = Consolidated().Document;
        Assert.Contains("paths > /orders > post > parameters[0] > name: page", Document());
        Assert.All([parameter, Password, Token, Key], secret => Assert.DoesNotContain(secret, document, StringComparison.Ordinal));
    }

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », chacune avec customer\.id, en JSON indenté$")]
    public void IndentedOrders(int count, string service) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index,
            "{\n  \"customer\": { \"id\": \"C-" + index + "\" },\n  \"lines\": [ 1, 2 ],\n  \"quantity\": 2\n}")));

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », dont les « tags » portent (\d+) mots vus chacun dans une seule création, (\d+) mots vus dans toutes et le mot « gift » dans (\d+) d'entre elles$")]
    public void OrdersWithRareTags(int count, string service, int rare, int common, int gift) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index, Tagged(index,
            [
                .. Enumerable.Range(0, rare).Where(word => word % count == index).Select(word => Word("rare", word)),
                .. Enumerable.Range(0, common).Select(word => Word("common", word)),
                .. index < gift ? ["gift"] : Array.Empty<string>(),
            ]))));

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », dont les « tags » portent chacune une clé UUID qui leur est propre, (\d+) mots vus dans toutes et le mot « fragile » dans (\d+) d'entre elles$")]
    public void OrdersWithValueKeys(int count, string service, int common, int fragile) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index, Tagged(index,
            [
                ObservedKey(index),
                .. Enumerable.Range(0, common).Select(word => Word("common", word)),
                .. index < fragile ? ["fragile"] : Array.Empty<string>(),
            ]))));

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », dont le « stock » de chacune porte, sous l'identifiant UUID de son entrepôt, une quantity et des lots$")]
    public void OrdersWithStock(int count, string service) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index,
            "{\"customer\":{\"id\":\"C-" + index + "\"},\"stock\":{\"" + ObservedKey(index) + "\":{\"quantity\":" + (index + 1) + ",\"lots\":[\"L-" + index + "\"]}}}")));

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », chacune avec 2 lignes « lines » portant un sku, dont une seule ligne sans quantity, et des « codes » faits de deux nombres et d'un texte$")]
    public void OrdersWithLines(int count, string service) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index,
            "{\"lines\":[{\"sku\":\"A-" + index + "\",\"quantity\":1},{\"sku\":\"B-" + index + "\"" + (index == 0 ? "" : ",\"quantity\":2") + "}],"
            + "\"codes\":[" + index + "," + (index + 1) + ",\"R-" + index + "\"]}")));

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », dont la « note » vaut tantôt un texte tantôt null, le « deletedAt » toujours null, le « pin » toujours masqué « \*\*\* » et le « code » tantôt null tantôt masqué$")]
    public void OrdersWithNulls(int count, string service) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index,
            "{\"note\":" + (index % 2 == 0 ? "\"livrer le matin\"" : "null") + ",\"deletedAt\":null,\"pin\":\"***\",\"code\":" + (index % 2 == 0 ? "null" : "\"***\"") + "}")));

    [Given(@"^le Collector de orders-team qui exporte (\d+) créations « POST /orders » du service « (\S+) », chacune avec customer\.id, dont les (\d+) premières au corps de requête tronqué$")]
    public void OrdersPartlyTruncated(int count, string service, int truncated) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(index,
            "{\"customer\":{\"id\":\"C-" + index + "\"}" + (index < truncated ? string.Empty : "}"))));

    [Given(@"^le Collector de orders-team qui exporte aussi (\d+) créations « POST /orders » de « (\S+) » dont chaque ligne « lines » porte un sku et, sous l'identifiant UUID de son entrepôt, la quantity qu'il en sert$")]
    public void OrdersWithWarehouseLines(int count, string service) =>
        traffic.Export(OrdersTeam, service, Enumerable.Range(0, count).Select(index => Created(200 + index,
            "{\"lines\":[{\"sku\":\"A-" + index + "\",\"" + ObservedKey(index) + "\":{\"quantity\":" + (index + 1) + "}}]}")));

    /// <summary>The preview's count of what the inference neither read nor wrote, by kind, nothing else.</summary>
    [Then(@"^l'aperçu compte, de ce que l'inférence n'a ni lu ni écrit, exactement :$")]
    public void PreviewUnread(DataTable unread) =>
        Assert.Equal(
            unread.Rows.Select(row => new UnreadView(row["genre"], int.Parse(row["nombre"], System.Globalization.CultureInfo.InvariantCulture))).ToList(),
            Previewed().Contract.Unread.ToList());

    [Then(@"^les « tags » du corps de requête de « POST /orders » écrivent (\d+) propriétés? et (un|aucun) dictionnaire additionalProperties$")]
    public void TagsSchema(int written, string dictionary)
    {
        var tags = RequestSchema + " > properties > tags";
        var properties = tags + " > properties > ";
        Assert.Equal(written, Document().Where(line => line.StartsWith(properties, StringComparison.Ordinal))
            .Select(line => line[properties.Length..].Split(FlatYaml.Separator)[0]).Distinct().Count());
        Assert.Equal(dictionary == "un", Document().Any(line => line.StartsWith(tags + " > additionalProperties", StringComparison.Ordinal)));
    }

    [Then(@"^l'OpenAPI proposé ne contient aucune des clés UUID observées$")]
    public void NoObservedKey()
    {
        var document = Consolidated().Document;
        Assert.All(Enumerable.Range(0, 40).Select(ObservedKey), key => Assert.DoesNotContain(key, document, StringComparison.Ordinal));
    }

    [Then(@"^le dictionnaire « (\S+) » de l'OpenAPI proposé décrit chaque entrepôt : « quantity » de type integer et « lots » un tableau de textes, tous deux exigés$")]
    public void StockEntries(string name)
    {
        var entry = RequestSchema + " > properties > " + name + " > additionalProperties";
        Assert.Equal(
            [
                entry + " > type: object",
                entry + " > properties > quantity > type: integer",
                entry + " > properties > lots > type: array",
                entry + " > properties > lots > items > type: string",
                entry + " > required[0]: quantity",
                entry + " > required[1]: lots",
            ],
            Under(entry));
    }

    [Then(@"^l'OpenAPI proposé décrit « (\S+) » comme un tableau dont les éléments exigent « (\S+) »$")]
    public void ArrayItems(string name, string required)
    {
        var at = RequestSchema + " > properties > " + name;
        Assert.Contains(at + " > type: array", Document());
        Assert.Equal([at + " > items > required[0]: " + required], Under(at + " > items").Where(line => line.Contains(" > required[", StringComparison.Ordinal)));
    }

    [Then(@"^l'OpenAPI proposé type « (\S+) » en string ou null, « (\S+) » en null et ne type ni « (\S+) » ni « (\S+) »$")]
    public void NullTypes(string nullable, string alwaysNull, string masked, string maskedOrNull)
    {
        NotTyped(maskedOrNull);
        var properties = RequestSchema + " > properties > ";
        Assert.Equal([properties + nullable + " > type[0]: string", properties + nullable + " > type[1]: null"], Under(properties + nullable));
        Assert.Equal([properties + alwaysNull + " > type: null"], Under(properties + alwaysNull));
        NotTyped(masked);
    }

    private void NotTyped(string name)
    {
        Assert.Empty(Under(RequestSchema + " > properties > " + name));
        Assert.True(RequestField(name).Required, name + " should be present in every body");
    }

    private InferredFieldView RequestField(string path) =>
        Operation("POST", "/orders").Fields.FirstOrDefault(field => field.Place == "request" && field.Path == path)
            ?? throw new Xunit.Sdk.XunitException("no request field " + path + " in " + Consolidated().Operations);

    private OperationView Operation(string method, string path) =>
        Consolidated().Operations.FirstOrDefault(operation => operation.Method == method && operation.Path == path)
            ?? throw new Xunit.Sdk.XunitException("no operation " + method + " " + path + " in " + Consolidated().Operations);

    private ConsolidatedContractViewModel Consolidated()
    {
        Assert.True(refusal is null, "refused: " + refusal);
        return consolidated!;
    }

    private TrafficContractPreview Previewed()
    {
        Assert.True(previewed is not null, "not previewed: " + refusal);
        return previewed!;
    }

    private IReadOnlyList<string> Document() => FlatYaml.Lines(Consolidated().Document);

    private IEnumerable<string> Under(string prefix) => Document().Where(line => line.StartsWith(prefix + " > ", StringComparison.Ordinal));

    private T? Attempt<T>(Func<T> call)
        where T : class
    {
        refusal = null;
        try
        {
            return call();
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
            return null;
        }
    }

    private async Task<T?> AttemptAsync<T>(Func<ValueTask<T>> call)
        where T : class
    {
        refusal = null;
        try
        {
            return await call();
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
            return null;
        }
    }

    private static Call Created(int index, string body) => Call.Post("/orders", body, "{\"id\":\"O-" + index + "\",\"status\":\"CREATED\"}");

    /// <summary>An order whose <c>tags</c> carries each of these names, set to true.</summary>
    private static string Tagged(int index, IEnumerable<string> names) =>
        "{\"customer\":{\"id\":\"C-" + index + "\"},\"tags\":{" + string.Join(',', names.Select(name => "\"" + name + "\":true")) + "}}";

    /// <summary>A name of words, never read as a value: <c>rareba</c>.</summary>
    private static string Word(string stem, int index) => stem + (char)('a' + (index / 26)) + (char)('a' + (index % 26));

    /// <summary>A key that reads as a value, its own for each order, the same on every run.</summary>
    private static string ObservedKey(int index) => new Guid(index + 1, 0x7a1b, 0x4c2d, 0x8e, 0x3f, 0x40, 0x51, 0x62, 0x73, 0x84, 0x95).ToString();

    private static Call Read(string path) => Call.Get(path, "{\"id\":\"" + path[(path.LastIndexOf('/') + 1)..] + "\",\"items\":[]}");

    /// <summary>A team without <c>.foundry/mappings.yaml</c>: every flow is bound by its service name or a label, or unmatched.</summary>
    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Traffic(teamSpaceId));

        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => new([]);
    }
}
