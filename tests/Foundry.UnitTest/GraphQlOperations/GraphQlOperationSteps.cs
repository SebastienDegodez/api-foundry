// Bindings of graphql-operation.feature, at the use-case level: the GraphQL schema Microcks holds is described by Contract governance and
// kept by the real store of files at the pass of the catalogue (ProjectApiOperationsUseCase), then read by Karim (ListGraphQlOperationsUseCase,
// ReadGraphQlOperationUseCase, ReadApiOperationUseCase, DownloadContractUseCase); the views of the partners and of the public are written by
// their own passes, in the same directory.
using System.Diagnostics;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Visibility;
using Reqnroll;

namespace Foundry.UnitTest.GraphQlOperations;

[Binding]
[Scope(Tag = "graphql-operation")]
public sealed class GraphQlOperationSteps : IDisposable, IKeptCatalogueGateway, IMicrocksGraphQlGateway
{
    private static readonly ApiIdentity Films = ApiIdentity.Of("films-graph", "1.0.0");
    private static readonly TeamSpaceId Team = new("movies-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout-team");
    private static readonly Uri Mocks = new("https://mocks.acme.test");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-graphql-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly List<string> served = ["QUERY allFilms", "QUERY film", "QUERY search", "QUERY node", "MUTATION addReview"];

    private readonly FileApiOperationsStore operations;
    private readonly FileVisibilityJournal visibilities;
    private readonly TextsWithGraphQl texts;
    private ApiOwner owner = ApiOwner.Of([Team]);
    private string? schema;
    private bool stopped;
    private bool beforeTheSchemas;
    private GraphQlOperationsViewModel? listed;
    private GraphQlOperationViewModel? opened;
    private DownloadedContract? file;
    private Exception? refusal;
    private GraphQlFieldViewModel? told;

    public GraphQlOperationSteps()
    {
        operations = new FileApiOperationsStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        texts = new TextsWithGraphQl(
            new PublishedContractTexts(new ImportedContractTextsOfDesign(new CatalogueSources()), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance),
            new GraphQlOfDesign(this),
            new ContractGraphQlDescriptions(new GraphQlSchemaDescriptions()));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private GraphQlOperationViewModel Page => refusal is null ? opened! : throw refusal;

    private GraphQlOperationDetailViewModel Detail => Page.Detail ?? throw new InvalidOperationException($"The operation is not read: {Page.Reading}.");

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^films-graph 1\.0\.0, API GraphQL de movies-team, dont Microcks tient le schéma :$")]
    public void TheSchema(string text) => schema = text;

    [Given("^Microcks tient pour films-graph un texte qui n'est pas un schéma GraphQL$")]
    public void AnotherText() => schema = "type Query { film(id: String: Film }";

    [Given("^Microcks sert films-graph sans tenir son schéma$")]
    public void NoSchema() => schema = null;

    [Given("^le schéma de films-graph (ne déclare que des abonnements|renomme ses types racines)$")]
    public void NothingServed(string how)
    {
        served.Clear();
        schema = "type Subscription { reviewAdded: Int }";
        if (how == "renomme ses types racines")
        {
            schema = "schema { query: Root subscription: Subscription } type Root { film: Int } " + schema;
        }
    }

    [Given("^la requête film de films-graph prend un argument imbriqué sur (\\d+) niveaux$")]
    public void Nested(int levels) => schema = "type Query { \"Un film, par son identifiant\" film(a: A0!): Int } "
        + Sdl.Many(levels - 1, rank => $"input A{rank} {{ a: A{rank + 1}! }}") + $" input A{levels - 1} {{ x: Int }}";

    [Given("^Microcks sert aussi la requête (.+) pour films-graph$")]
    public void AlsoServed(string operation) => served.Add("QUERY " + operation);

    [Given("^une passe faite avant que Foundry garde les schémas GraphQL$")]
    public void APassBefore() => beforeTheSchemas = true;

    [Given("^Microcks ne répond plus après une passe$")]
    public async Task NoLongerAnswers()
    {
        await PassAsync();
        stopped = true;
    }

    [Given("^films-graph est privée à movies-team$")]
    public Task Private() => ShownAsync(ApiVisibility.Private);

    [Given("^films-graph n'a pas de propriétaire$")]
    public void Unowned() => owner = ApiOwner.Common();

    [Given("^films-graph est publique, et ouverte à Lumen Bank$")]
    public async Task OpenToTheOutside()
    {
        await ShownAsync(ApiVisibility.Public);
        await new DecidePartnerOpeningUseCase(this, companies, new FilePartnerDecisionJournal(directory), clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Films.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [When("^Karim ouvre la page de films-graph$")]
    public async Task KarimOpensTheApi()
    {
        await PassAsync();
        listed = await ListedAsync();
    }

    [When("^Karim ouvre la (requête|modification) (\\S+)$")]
    public Task KarimOpens(string verb, string operation) => OpenAsync(Films.Name, KeyOf(verb, operation), Karim);

    [When("^Léa, de Lumen Bank, ouvre la requête (\\S+)$")]
    public Task LeaOpens(string operation) => OpenAsync(Films.Name, KeyOf("requête", operation), PartnerUser.Of(LumenBank.Id.Value));

    [When("^Karim télécharge le contrat de films-graph$")]
    public async Task KarimDownloads()
    {
        await PassAsync();
        file = await new DownloadContractUseCase(this, texts, new NoOtherContractTexts(), new GraphQlSchemaTexts(new GraphQlOfDesign(this)), Karim).HandleAsync(new DownloadContractQuery(Films.Name), Stop);
    }

    [Then("^il lit les (requêtes|modifications) :$")]
    public void TheGroup(string group, Table expected)
    {
        var verb = group == "requêtes" ? "QUERY " : "MUTATION ";
        Assert.Equal(
            expected.Rows.Select(row => (verb + row["opération"], row["description"])),
            listed!.Operations.Where(operation => operation.Operation.StartsWith(verb, StringComparison.Ordinal)).Select(operation => (operation.Operation, operation.Description ?? string.Empty)));
    }

    [Then("^il lit que l'abonnement (\\S+) n'est pas simulé par Microcks$")]
    public void NotSimulated(string name)
    {
        Assert.Equal([name], listed!.Subscriptions);
        Assert.DoesNotContain(listed.Operations, operation => operation.Operation.EndsWith(name, StringComparison.Ordinal));
    }

    [Then("^la page dit que Microcks ne sert aucune opération de ce schéma$")]
    public void NoneServed()
    {
        Assert.Equal(GraphQlReading.Unserved, listed!.Reading);
        Assert.Empty(listed.Operations);
    }

    [Then("^la page ne donne pas d'appel à copier$")]
    public void NoCall() => Assert.Null(Detail.Call);

    [Then("^le champ (\\S+) du type (\\S+) dit que son type est « (.+) »$")]
    public void TheTypeOfAField(string field, string type, string description) => Assert.Equal(description, (told = Field(type, field)).TypeDescription);

    [Then("^ses valeurs ont le sens :$")]
    public void TheMeaningOfTheValues(Table expected) =>
        Assert.Equal(expected.Rows.Select(row => (row["valeur"], row["sens"])), told!.Values.Select(value => (value.Value, value.Description ?? string.Empty)));

    [Then("^l'opération dit « (.+) »$")]
    public void TheOperationSays(string description) => Assert.Equal(description, Detail.Result.Description);

    [Then("^il envoie :$")]
    public void HeSends(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["nom"], row["type"], row["vide possible"], row["défaut"], row["sens"])),
        Detail.Arguments.Shown.Select(field => (field.Name, field.Type, Nullable(field), field.Default ?? string.Empty, field.Description ?? string.Empty)));

    [Then("^il reçoit un résultat « (.+) », qui peut être vide$")]
    public void HeReceives(string type) => Assert.Equal((type, true), (Detail.Result.Type, Detail.Result.Nullable));

    [Then("^il reçoit une liste « (.+) », jamais vide$")]
    public void HeReceivesAList(string type) => Assert.Equal((type, false), (Detail.Result.Type, Detail.Result.Nullable));

    [Then("^le type (\\S+), « (.+) », a les champs :$")]
    public void TheFieldsOfTheType(string name, string description, Table expected)
    {
        var type = Detail.Types.Choices.Single(choice => choice.Name == name);
        Assert.Equal((description, 0, 0), (type.Description, type.Fields.LeftOut, Detail.Types.LeftOut));
        Assert.Equal(
            expected.Rows.Select(row => (row["nom"], row["type"], row["vide possible"], row["sens"], row["déprécié"])),
            type.Fields.Shown.Select(field => (field.Name, field.Type, Nullable(field), field.Description ?? string.Empty, field.Deprecation ?? string.Empty)));
    }

    [Then("^le champ (\\S+) du type (\\S+) vaut l'un de « (.+) », dont (\\S+) est déprécié$")]
    public void TheValues(string field, string type, string values, string deprecated)
    {
        var listedValues = Field(type, field).Values;
        Assert.Equal(values, string.Join(", ", listedValues.Select(value => value.Value)));
        Assert.Equal([deprecated], listedValues.Where(value => value.Deprecated).Select(value => value.Value));
    }

    [Then("^le champ (\\S+) du type (\\S+) prend les arguments « (.+) »$")]
    public void TheArgumentsOfAField(string field, string type, string arguments) => Assert.Equal([arguments], Field(type, field).Arguments);

    [Then("^le champ (\\S+) du type (\\S+) donne le type (\\S+), sans ses champs$")]
    public void StopsAtTheLoop(string field, string type, string named)
    {
        Assert.Equal(named, Field(type, field).Type.Trim('[', ']', '!'));
        Assert.DoesNotContain(Fields(type), other => other.Name.StartsWith(field, StringComparison.Ordinal) && other.Name.Length > field.Length);
    }

    [Then("^il choisit parmi les types « (.+) »$")]
    public void TheTypes(string names) => Assert.Equal(names, string.Join(", ", Detail.Types.Choices.Select(type => type.Name)));

    [Then("^il copie la requête :$")]
    public void TheQuery(string query) => Assert.Equal(query.ReplaceLineEndings("\n"), Detail.Call!.Query);

    [Then("^il copie les variables :$")]
    public void TheVariables(string variables) => Assert.Equal(variables.ReplaceLineEndings("\n"), Detail.Call!.Variables);

    [Then("^il copie la commande :$")]
    public void TheCommand(string command) => Assert.Equal(command.ReplaceLineEndings("\n"), Detail.Call!.Curl);

    [Then("^la page de films-graph donne l'adresse « (.+) », sans essai$")]
    public async Task TheAddress(string address)
    {
        var page = await ApiPageAsync(Page.Operation);
        Assert.Equal(address, page.MockAddress);
        Assert.Null(page.Operation!.Trial);
        Assert.Equal("https://mocks.acme.test/#/services/films-graph:1.0.0?operation=film", Page.MicrocksUrl);
    }

    /// <summary>The shell itself reads the command, where a curl of the test only writes each word it was given: a text that left its quotes would print a word more.</summary>
    [Then("^la commande, lue par un shell, n'est qu'un curl avec le même appel$")]
    public async Task OnlyACurl()
    {
        var start = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("curl() { for word in \"$@\"; do printf '%s\\036' \"$word\"; done; }\n" + Detail.Call!.Curl);
        using var shell = Process.Start(start)!;
        var said = await shell.StandardOutput.ReadToEndAsync(Stop);
        Assert.Empty(await shell.StandardError.ReadToEndAsync(Stop));
        await shell.WaitForExitAsync(Stop);

        var words = said.Split('\u001e');
        Assert.Equal(["-X", "POST", "https://mocks.acme.test/graphql/films-graph/1.0.0", "-H", "Content-Type: application/json", "--data-raw"], words[..6]);
        Assert.Equal((8, string.Empty), (words.Length, words[7]));
        using var sent = JsonDocument.Parse(words[6]);
        Assert.Equal(Detail.Call.Query, sent.RootElement.GetProperty("query").GetString());
        Assert.Equal("x'; echo INJECTED; echo '$(echo INJECTED)`echo INJECTED`", sent.RootElement.GetProperty("variables").GetProperty("id").GetString());
    }

    [Then("^il reçoit « (.+) », identique au schéma que Microcks tient$")]
    public void HeDownloads(string name) => Assert.Equal((name, schema, true), (file!.Name, file.Text, file.GraphQl));

    [Then("^la page de films-graph propose de le télécharger$")]
    public async Task ThePageOffersIt() => Assert.True((await ApiPageAsync(null)).Downloadable);

    [Then("^la page dit que le schéma est illisible, sans argument, champ ni appel$")]
    public void Unreadable() => Assert.Equal((GraphQlReading.Unreadable, null), (Page.Reading, Page.Detail));

    [Then("^films-graph garde ses requêtes et ses modifications, sans description$")]
    public async Task KeepsItsOperations()
    {
        var page = await ListedAsync();
        Assert.Equal(GraphQlReading.Unreadable, page.Reading);
        Assert.Equal(served, page.Operations.Select(operation => operation.Operation));
        Assert.All(page.Operations, operation => Assert.Null(operation.Description));
    }

    [Then("^la page dit que le schéma ne décrit pas cette opération$")]
    public void Undescribed() => Assert.Equal((GraphQlReading.Undescribed, null), (Page.Reading, Page.Detail));

    [Then("^la page dit que la prochaine passe lira l'opération$")]
    public void Awaited() => Assert.Equal((GraphQlReading.Awaited, null), (Page.Reading, Page.Detail));

    [Then("^il lit que l'opération est introuvable, et celles que l'API sert$")]
    public void NotFound() => Assert.Equal(served, Assert.IsType<OperationNotFoundException>(refusal).Known);

    [Then("^il reçoit la même réponse que pour une API qui n'existe pas$")]
    public async Task AsForAnUnknownApi()
    {
        var hidden = Assert.IsType<ApiNotInCatalogueException>(refusal);
        Assert.IsType<ApiNotInCatalogueException>(await Record.ExceptionAsync(ListedAsync));
        await OpenAsync(new ApiName("acme-inexistante"), "QUERY film", Karim);
        Assert.Equal(Assert.IsType<ApiNotInCatalogueException>(refusal).Message, hidden.Message);
    }

    [Then("^il lit qu'aucune équipe ne possède l'API$")]
    public async Task OwnedByNobody()
    {
        Assert.IsType<ApiWithoutOwnerException>(refusal);
        Assert.IsType<ApiWithoutOwnerException>(await Record.ExceptionAsync(ListedAsync));
    }

    [Then("^elle est refusée$")]
    public void ThePartnerIsRefused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then("^ni la page de Léa ni la page publique ne disent un argument, un champ ou une description du schéma$")]
    public async Task NothingOutside()
    {
        var (journal, before) = (new FilePartnerDecisionJournal(directory), Files());
        var (partners, open) = (new FilePartnerCatalogueStore(directory), new FilePublicCatalogueStore(directory));
        await new ProjectPartnerCataloguesUseCase(this, PartnerContentOf.Of(operations), journal, companies, partners).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        await new ProjectPublicCatalogueUseCase(this, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Stop);

        var views = string.Join('\n', Files().Except(before).Select(File.ReadAllText));
        Assert.Contains("QUERY film", views, StringComparison.Ordinal);
        Assert.All(["filmId", "rating", "ReviewInput", "par son identifiant", "Un film de", "reviewAdded"], secret => Assert.DoesNotContain(secret, views, StringComparison.Ordinal));
        Assert.DoesNotContain("SchemaHeld", views, StringComparison.OrdinalIgnoreCase);
    }

    [Then("^le contexte de cette opération renvoie au schéma à télécharger$")]
    public async Task TheContext()
    {
        var context = new WriteOperationContextUseCase(new MessagesOperationContextWording()).Handle(new WriteOperationContextQuery(await ApiPageAsync(Page.Operation), Language.French));
        Assert.Contains("QUERY film", context, StringComparison.Ordinal);
        Assert.Contains("lisez-le dans le schéma de l'API", context, StringComparison.Ordinal);
        Assert.Contains("/films-graph/contract)", context, StringComparison.Ordinal);
        Assert.DoesNotContain("## Champs", context, StringComparison.Ordinal);
    }

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(Catalogue());

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    ValueTask<IReadOnlyList<string>> IMicrocksGraphQlGateway.GraphQlOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        stopped ? throw new MicrocksUnavailableException() : ValueTask.FromResult<IReadOnlyList<string>>(served);

    ValueTask<ContractDocument?> IMicrocksGraphQlGateway.GraphQlSchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(schema is null ? null : new ContractDocument("films.graphql", schema));

    private InternalCatalogue Catalogue() => InternalCatalogue.Of(
        CatalogueEntries.MostRecentOf([new CatalogueEntry(new ServedApi(Films, new ApiProtocol("GRAPHQL")), new ApiImport(owner, new ImportDate(clock.Now)))]),
        new CataloguePass(new CatalogueTimeline(clock.Now, VersionsInForce.Of([Films], [])), ProposedVersions.Of(VersionComparisons.None)));

    private Task ShownAsync(ApiVisibility visibility) => visibilities.RecordAsync(Films.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", Team), clock.Now)), Stop);

    private async Task PassAsync()
    {
        if (beforeTheSchemas)
        {
            await operations.WriteAsync(Films, new CatalogueOperationDescription([.. served.Select(key => new CatalogueOperation(key, null, null, []))]), new OperationsTraffic(clock.Now, []), [], Stop);
            return;
        }

        var sources = new CatalogueSources();
        await sources.WriteAsync(Catalogue(), Stop);
        await new ProjectApiOperationsUseCase(sources, texts, operations, sources, NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Stop);
    }

    private async Task OpenAsync(ApiName api, string operation, IUserAuthorization person)
    {
        await PassAsync();
        refusal = await Record.ExceptionAsync(async () =>
            opened = await new ReadGraphQlOperationUseCase(this, operations, operations, Mocks, person).HandleAsync(new ReadGraphQlOperationQuery(api, operation), Stop));
    }

    private Task<GraphQlOperationsViewModel> ListedAsync() => new ListGraphQlOperationsUseCase(this, operations, operations, Karim).HandleAsync(new ListGraphQlOperationsQuery(Films.Name), Stop);

    private Task<ApiOperationViewModel> ApiPageAsync(string? operation) =>
        new ReadApiOperationUseCase(this, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), Mocks, Karim)
            .HandleAsync(new ReadApiOperationQuery(Films.Name, operation), Stop);

    private IReadOnlyList<GraphQlFieldViewModel> Fields(string type) => Detail.Types.Choices.Single(choice => choice.Name == type).Fields.Shown;

    private GraphQlFieldViewModel Field(string type, string name) => Fields(type).Single(field => field.Name == name);

    private string[] Files() => Directory.GetFiles(directory, "*", SearchOption.AllDirectories);

    private static string KeyOf(string verb, string operation) => (verb == "requête" ? "QUERY " : "MUTATION ") + operation;

    private static string Nullable(GraphQlFieldViewModel field) => field.Nullable ? "oui" : "non";
}
