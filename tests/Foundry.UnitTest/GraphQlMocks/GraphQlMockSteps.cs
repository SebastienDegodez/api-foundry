// Bindings of graphql-mock.feature, at the use-case level: the answer of Microcks for a GraphQL API, written as a real one (1.16.0) writes
// it, is read by its own reader, kept by the real store of files at the pass of the catalogue (ProjectApiOperationsUseCase), then read by Karim
// (ReadGraphQlOperationUseCase); the views of the partners and of the public are written by their own passes, in the same directory.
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
using Foundry.Infrastructure.Microcks;
using Foundry.Toolkit.JsonTrees;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Visibility;
using Reqnroll;

namespace Foundry.UnitTest.GraphQlMocks;

[Binding]
[Scope(Tag = "graphql-mock")]
public sealed class GraphQlMockSteps : IDisposable, IKeptCatalogueGateway, IMicrocksGraphQlGateway
{
    private static readonly ApiIdentity Films = ApiIdentity.Of("films-graph", "1.0.0");
    private static readonly TeamSpaceId Team = new("movies-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout-team");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-graphql-mock-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly HeldGraphQl held = new("QUERY film", "QUERY allFilms", "MUTATION addStar");
    private readonly List<DeliveredApiExample> reviewed = [];
    private readonly FileApiOperationsStore operations;
    private readonly FileVisibilityJournal visibilities;
    private readonly TextsWithGraphQl texts;
    private Uri? console = new("https://mocks.acme.test");
    private string schema = string.Empty;
    private bool stopped;
    private bool beforeTheExamples;
    private GraphQlOperationViewModel? opened;
    private Exception? refusal;

    public GraphQlMockSteps()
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

    private GraphQlMockViewModel Mock => Page.Mock ?? throw new InvalidOperationException("The mock of the operation is not known.");

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^films-graph 1\.0\.0, API GraphQL de movies-team, dont Microcks tient le schéma :$")]
    public void TheSchema(string text) => schema = text;

    [Given("^Microcks tient pour films-graph un texte qui n'est pas un schéma GraphQL$")]
    public void AnotherText() => schema = "type Query { film(id: String: Film }";

    [Given("^Microcks choisit la réponse de « (.+) » d'après « (.+) »$")]
    public void ByItsArguments(string operation, string arguments) => held.Dispatch(operation, "QUERY_ARGS", arguments);

    [Given("^Microcks ne distingue pas les appels de « (.+) »$")]
    public void NotToldApart(string operation) => held.Dispatch(operation, null, null);

    [Given("^l'équipe a écrit dans Microcks la règle de réponse de « (.+) »$")]
    public void ByARule(string operation) => held.Dispatch(operation, "SCRIPT", "return 'Un nouvel espoir'");

    [Given("^Microcks sert aussi « (.+) », choisie d'après « (.+) »$")]
    public void AlsoServed(string operation, string arguments)
    {
        schema = schema.Replace("type Mutation {", "type Mutation { film(id: String): Film", StringComparison.Ordinal);
        held.Dispatch(operation, "QUERY_ARGS", arguments);
    }

    [Given("^Microcks tient pour « (.+) » les exemples :$")]
    public void TheExamples(string operation, Table examples)
    {
        held.Forget(operation);
        foreach (var row in examples.Rows)
        {
            held.Hold(operation, row["exemple"], row["requête"], row["variables"], row["réponse"]);
        }
    }

    [Given("^la réponse de « (.+) » de « QUERY film » a le statut (\\d+) dans Microcks$")]
    public void WithStatus(string example, string status)
    {
        held.Forget("QUERY film");
        held.Hold("QUERY film", example, "query film($id: String) { film(id: $id) { id } }", """{"id":"abc"}""", """{"data":{"film":{"id":"abc"}}}""", status);
    }

    [Given("^Microcks exige l'en-tête « (.+) » de chaque appel de « (.+) »$")]
    public void Requires(string header, string operation) => held.Require(operation, header);

    [Given("^la requête de « (.+) » demande des champs sur (\\d+) niveaux$")]
    public void Nested(string example, int levels)
    {
        held.Forget("QUERY film");
        held.Hold("QUERY film", example, "query film($id: String) { film(id: $id) " + string.Concat(Enumerable.Repeat("{ next ", levels)) + "{ id }" + new string('}', levels) + " }",
            """{"id":"abc"}""", """{"data":{"film":{"id":"abc"}}}""");
    }

    [Given("^Microcks tient aussi pour « MUTATION film » l'exemple « (.+) »$")]
    public void AlsoHolds(string example) =>
        held.Hold("MUTATION film", example, "mutation film($id: String) { film(id: $id) { id } }", """{"id":"m"}""", """{"data":{"film":{"id":"m"}}}""");

    [Given("^Microcks tient pour « QUERY film » (\\d+) exemples$")]
    public void Many(int count)
    {
        held.Forget("QUERY film");
        for (var number = 1; number <= count; number++)
        {
            HoldSized("exemple " + number, 1);
        }
    }

    [Given("^Microcks tient pour « QUERY film » un exemple de (\\d+) caractères, puis 1 petit$")]
    public void AHugeOne(int characters)
    {
        held.Forget("QUERY film");
        HoldSized("géant", characters);
        HoldSized("petit", 1);
    }

    [Given("^Inès a relu « (.+) » de « (.+) » dans Foundry$")]
    public void Reviewed(string example, string operation) => reviewed.Add(new DeliveredApiExample(
        new ExampleOfOperation(new OperationKey(operation), example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", null), new ValueList<string>([])), new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", clock.Now), clock.Now), null))));

    [Given("^Foundry ne connaît pas l'adresse de Microcks pour le navigateur$")]
    public void NoConsole() => console = null;

    [Given("^une passe faite avant que Foundry garde les exemples GraphQL$")]
    public void APassBefore() => beforeTheExamples = true;

    [Given("^une passe a gardé les exemples, puis Microcks s'est arrêté$")]
    public async Task ThenStopped()
    {
        await PassAsync();
        stopped = true;
    }

    [Given("^films-graph est privée à movies-team$")]
    public Task Private() => ShownAsync(ApiVisibility.Private);

    [Given("^films-graph est publique, et ouverte à Lumen Bank$")]
    public async Task OpenToTheOutside()
    {
        await ShownAsync(ApiVisibility.Public);
        await new DecidePartnerOpeningUseCase(this, companies, new FilePartnerDecisionJournal(directory), clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Films.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [When("^Karim ouvre « (.+) »$")]
    public Task KarimOpens(string operation) => OpenAsync(operation, Karim);

    [When("^Léa, de Lumen Bank, ouvre « (.+) »$")]
    public Task LeaOpens(string operation) => OpenAsync(operation, PartnerUser.Of(LumenBank.Id.Value));

    [Then("^il lit les exemples :$")]
    public void HeReads(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["exemple"], row["requête"], row["variables"], row["réponse"], row["relu"])),
        Mock.Examples.Select(example => (example.Name, example.Query, example.Variables!, example.Response, example.Reviewed ? "oui" : "non")));

    [Then("^le mock rend « (.+) » à son appel$")]
    public void GivenToItsCall(string example) => Assert.Equal((GraphQlAnswered.Itself, null), (Example(example).Answered, Example(example).Given));

    [Then("^il copie de « (.+) » la commande :$")]
    public void TheCommand(string example, string command) => Assert.Equal(command.ReplaceLineEndings("\n"), Example(example).Curl);

    [Then("^il peut copier la commande de « (.+) »$")]
    public void ACommand(string example) => Assert.StartsWith("curl -X POST 'https://mocks.acme.test/graphql/films-graph/1.0.0' ", Example(example).Curl, StringComparison.Ordinal);

    /// <summary>The shell itself reads the command, where a curl of the test only writes each word it was given: a text that left its quotes would print a word more.</summary>
    [Then("^la commande de « (.+) », lue par un shell, n'est qu'un curl avec le même appel$")]
    public async Task OnlyACurl(string example)
    {
        var start = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("curl() { for word in \"$@\"; do printf '%s\\036' \"$word\"; done; }\n" + Example(example).Curl);
        using var shell = Process.Start(start)!;
        var said = await shell.StandardOutput.ReadToEndAsync(Stop);
        Assert.Empty(await shell.StandardError.ReadToEndAsync(Stop));
        await shell.WaitForExitAsync(Stop);

        var words = said.Split('\u001e');
        Assert.Equal((8, string.Empty), (words.Length, words[7]));
        using var sent = JsonDocument.Parse(words[6]);
        Assert.Equal(Example(example).Query, sent.RootElement.GetProperty("query").GetString());
        Assert.Equal("x'; echo INJECTED; echo '$(echo INJECTED)", sent.RootElement.GetProperty("variables").GetProperty("id").GetString());
    }

    [Then("^la page dit que le mock rend « (.+) » à l'appel de « (.+) »$")]
    public void GivesAnother(string given, string example) => Assert.Equal(
        given == "rien" ? (GraphQlAnswered.Nothing, null) : (GraphQlAnswered.Another, given),
        (Example(example).Answered, Example(example).Given));

    [Then("^la page dit que Foundry ne sait pas si le mock rend « (.+) » à son appel$")]
    public void NotKnown(string example) => Assert.Equal((GraphQlAnswered.Untold, null), (Example(example).Answered, Example(example).Given));

    [Then("^« (.+) » est (relu|non relu)$")]
    public void IsReviewed(string example, string reviewed) => Assert.Equal(reviewed == "relu", Example(example).Reviewed);

    [Then("^elle ne donne aucune commande pour « (.+) »$")]
    public void NoCommand(string example) => Assert.Null(Example(example).Curl);

    [Then("^la requête de « (.+) » reste lisible$")]
    public void StillAQuery(string example) => Assert.Contains("film(id:", Example(example).Query, StringComparison.Ordinal);

    [Then("^la page dit que le mock rend toujours son premier exemple$")]
    public void AlwaysTheFirst() => Assert.Equal(GraphQlDispatch.First, Mock.Dispatch);

    [Then("^la page dit que Foundry ne sait pas ce que le mock rend à l'appel de « (.+) »$")]
    public void NotTold(string example) => Assert.Equal((GraphQlDispatch.Rule, GraphQlAnswered.Untold), (Mock.Dispatch, Example(example).Answered));

    [Then("^la page dit que le mock n'a rien à répondre$")]
    public void NothingToAnswer()
    {
        Assert.Empty(Mock.Examples);
        Assert.Equal(0, Mock.LeftOut);
    }

    [Then("^l'appel à copier n'a pas de commande vers le mock$")]
    public void TheCallHasNoCommand()
    {
        Assert.NotEmpty(Page.Detail!.Call!.Query);
        Assert.Null(Page.Detail.Call.Curl);
    }

    [Then("^l'appel à copier a une commande vers le mock$")]
    public void TheCallHasItsCommand() => Assert.NotNull(Page.Detail!.Call!.Curl);

    [Then("^depuis « (.+) », « Ouvrir dans Microcks » mène à « (.+) »$")]
    public void OpenedInMicrocks(string example, string address) => Assert.Equal(address, Example(example).MicrocksUrl);

    [Then("^les (\\d+) exemples n'ont ni commande ni lien vers Microcks$")]
    public void NoAddress(int count)
    {
        Assert.Equal(count, Mock.Examples.Count);
        Assert.All(Mock.Examples, example => Assert.Equal((null, null), (example.Curl, example.MicrocksUrl)));
    }

    [Then("^la page dit que le schéma est illisible$")]
    public void Unreadable() => Assert.Equal((GraphQlReading.Unreadable, null), (Page.Reading, Page.Detail));

    [Then("^les (\\d+) exemples restent lisibles$")]
    public void StillReadable(int count) => Assert.Equal((count, "Un nouvel espoir"), (Mock.Examples.Count, Mock.Examples[0].Name));

    [Then("^la page montre l'opération, et dit que la prochaine passe lira ses exemples$")]
    public void Awaited()
    {
        Assert.Equal(GraphQlReading.Read, Page.Reading);
        Assert.Null(Page.Mock);
        Assert.NotNull(Page.Detail!.Call!.Curl);
    }

    [Then("^il lit (\\d+) exemples, et que (\\d+) autres ne sont pas montrés$")]
    public void SomeLeftOut(int shown, int leftOut) => Assert.Equal((shown, leftOut), (Mock.Examples.Count, Mock.LeftOut));

    [Then("^il ne lit que l'exemple « (.+) »$")]
    public void OnlyThisOne(string example)
    {
        Assert.Equal(example, Assert.Single(Mock.Examples).Name);
        Assert.Equal(GraphQlAnswered.Itself, Example(example).Answered);
    }

    [Then("^elle est refusée$")]
    public void Refused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then("^il lit que l'API est inconnue$")]
    public void Unknown() => Assert.IsType<ApiNotInCatalogueException>(refusal);

    [Then("^ni la page de Léa ni la page publique ne disent un exemple$")]
    public async Task NothingOutside()
    {
        var (journal, before) = (new FilePartnerDecisionJournal(directory), Files());
        var (partners, open) = (new FilePartnerCatalogueStore(directory), new FilePublicCatalogueStore(directory));
        await new ProjectPartnerCataloguesUseCase(this, PartnerContentOf.Of(operations), journal, companies, partners).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        await new ProjectPublicCatalogueUseCase(this, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Stop);

        var views = string.Join('\n', Files().Except(before).Select(File.ReadAllText));
        Assert.Contains("QUERY film", views, StringComparison.Ordinal);
        Assert.All(["nouvel espoir", "Lucas", "$id"], secret => Assert.DoesNotContain(secret, views, StringComparison.OrdinalIgnoreCase));
    }

    [Then("^le contexte de l'opération pour un agent ne porte aucun exemple$")]
    public async Task NoneForAnAgent()
    {
        Assert.NotEmpty(Mock.Examples);
        var page = await new ReadApiOperationUseCase(this, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), console, Karim)
            .HandleAsync(new ReadApiOperationQuery(Films.Name, Page.Operation), Stop);
        var context = new WriteOperationContextUseCase(new MessagesOperationContextWording()).Handle(new WriteOperationContextQuery(page, Language.French));
        Assert.All(["nouvel espoir", "Lucas"], secret => Assert.DoesNotContain(secret, context, StringComparison.OrdinalIgnoreCase));
    }

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(Catalogue());

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    ValueTask<IReadOnlyList<string>> IMicrocksGraphQlGateway.GraphQlOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        stopped ? throw new MicrocksUnavailableException() : ValueTask.FromResult(held.Operations());

    ValueTask<ContractDocument?> IMicrocksGraphQlGateway.GraphQlSchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(new ContractDocument("films.graphql", schema));

    ValueTask<IReadOnlyList<GraphQlOperationMock>?> IMicrocksGraphQlGateway.GraphQlMocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(beforeTheExamples ? null : MicrocksGraphQlMocks.Of(JsonTree.Read(held.Json())));

    private void HoldSized(string name, int characters) => held.Hold(
        "QUERY film", name, "query film($id: String) { film(id: $id) { id } }", "{\"id\":\"" + name + "\"}", "{\"data\":{\"film\":{\"id\":\"" + new string('x', characters) + "\"}}}");

    private GraphQlExampleViewModel Example(string name) => Mock.Examples.Single(example => example.Name == name);

    private InternalCatalogue Catalogue() => InternalCatalogue.Of(
        CatalogueEntries.MostRecentOf([new CatalogueEntry(new ServedApi(Films, ApiProtocol.GraphQl), new ApiImport(ApiOwner.Of([Team]), new ImportDate(clock.Now))).ExaminedAs(ApiExamples.Of(reviewed))]),
        new CataloguePass(new CatalogueTimeline(clock.Now, VersionsInForce.Of([Films], [])), ProposedVersions.Of(VersionComparisons.None)));

    private Task ShownAsync(ApiVisibility visibility) => visibilities.RecordAsync(Films.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", Team), clock.Now)), Stop);

    private async Task PassAsync()
    {
        var sources = new CatalogueSources();
        await sources.WriteAsync(Catalogue(), Stop);
        await new ProjectApiOperationsUseCase(sources, texts, operations, sources, NoExampleRequests.Instance).HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Stop);
    }

    private async Task OpenAsync(string operation, IUserAuthorization person)
    {
        await PassAsync();
        refusal = await Record.ExceptionAsync(async () =>
            opened = await new ReadGraphQlOperationUseCase(this, operations, operations, console, person).HandleAsync(new ReadGraphQlOperationQuery(Films.Name, operation), Stop));
    }

    private string[] Files() => Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
}
