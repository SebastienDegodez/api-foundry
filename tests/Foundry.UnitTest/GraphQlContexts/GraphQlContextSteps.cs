// Bindings of graphql-context.feature, at the use-case level: what Microcks holds of films-graph is read by its own reader, kept by the real pass
// in the real store of files, then searched, and written in Markdown as the entry point does for the tool get_operation of API Foundry MCP: the
// page of the operation, what its schema says of it, then their Markdown; the views of the partners and of the public are written by their passes.
using System.Text.RegularExpressions;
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
using Foundry.UnitTest.AgentCards;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.GraphQlMocks;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Visibility;
using Reqnroll;

namespace Foundry.UnitTest.GraphQlContexts;

[Binding]
[Scope(Tag = "graphql-context")]
public sealed class GraphQlContextSteps : IDisposable, IKeptCatalogueGateway, IMicrocksGraphQlGateway
{
    private static readonly ApiIdentity Films = ApiIdentity.Of("films-graph", "1.0.0");
    private static readonly TeamSpaceId Team = new("movies-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout-team");
    private static readonly MessagesOperationContextWording Wording = new();
    private static readonly Uri Mocks = new("https://mocks.acme.test");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-graphql-contexts-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly HeldGraphQl held = new("QUERY film", "QUERY search", "QUERY oldFilms", "MUTATION addReview");
    private readonly List<DeliveredApiExample> reviewed = [];
    private readonly FileApiOperationsStore operations;
    private readonly FileVisibilityJournal visibilities;
    private readonly TextsWithGraphQl texts;
    private readonly SearchCatalogueUseCase search;
    private ApiOwner owner = ApiOwner.Of([Team]);
    private string schema = string.Empty;
    private bool deliveriesReadWhole = true;
    private bool beforeTheSchemas;
    private CatalogueSearchViewModel? found;
    private string? answer;
    private Exception? refusal;

    public GraphQlContextSteps()
    {
        operations = new FileApiOperationsStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        texts = new TextsWithGraphQl(
            new PublishedContractTexts(new ImportedContractTextsOfDesign(new CatalogueSources()), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance),
            new GraphQlOfDesign(this),
            new ContractGraphQlDescriptions(new GraphQlSchemaDescriptions()));
        search = new SearchCatalogueUseCase(this, SearchedIn.Of(operations, schemas: operations), NoAgentCards.Instance, new AgentCardReader(), Karim);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private string Markdown => refusal is null ? answer! : throw refusal;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^films-graph 1\.0\.0, API GraphQL de movies-team, dont Microcks tient le schéma :$")]
    public void TheSchema(string text) => schema = text;

    [Given("^Microcks tient pour films-graph un texte qui n'est pas un schéma GraphQL$")]
    public void AnotherText() => schema = "type Query { film(id: String: Film }";

    [Given("^Microcks choisit la réponse de « (.+) » d'après « (.+) »$")]
    public void ByItsArguments(string operation, string arguments) => held.Dispatch(operation, "QUERY_ARGS", arguments);

    [Given("^Microcks tient pour « (.+) » les exemples :$")]
    public void TheExamples(string operation, Table examples)
    {
        foreach (var row in examples.Rows)
        {
            held.Hold(operation, row["exemple"], row["requête"], row["variables"], row["réponse"]);
        }
    }

    [Given("^Microcks tient pour « (.+) » (\\d+) exemples relus, de (\\d+) caractères chacun$")]
    public void LongExamples(string operation, int count, int characters)
    {
        held.Forget(operation);
        for (var number = 1; number <= count; number++)
        {
            held.Hold(operation, "exemple " + number, "query film($id: String!) { film(id: $id) { title } }", "{\"id\":\"" + number + "\"}", "{\"data\":{\"film\":{\"title\":\"" + new string('x', characters) + "\"}}}");
            Reviewed("exemple " + number, operation, "technique");
        }
    }

    [Given("^le schéma de films-graph donne pour « QUERY film » (\\d+) types de (\\d+) champs, chacun décrit en (\\d+) caractères$")]
    public void ManyTypes(int types, int fields, int characters) => schema =
        "type Query { film: Film search: Int oldFilms: Int }\ntype Mutation { addReview: Int }\nunion Film = " + string.Join(" | ", Enumerable.Range(1, types).Select(type => "Part" + type)) + "\n"
        + string.Join('\n', Enumerable.Range(1, types).Select(type => $"type Part{type} {{ " + string.Join(' ', Enumerable.Range(1, fields).Select(field => $"\"{new string('d', characters)}\" f{field}: Int")) + " }"));

    [Given("^le schéma de films-graph donne (\\d+) requêtes d'un même type, qui ouvre (\\d+) champs$")]
    public void ManyOperations(int count, int fields)
    {
        held.Serve([.. Enumerable.Range(0, count).Select(query => "QUERY q" + query)]);
        schema = "type Query { " + Written(count, query => $"q{query}(arg{query}: Int): Film") + " }\ntype Film { titre: Int suite: Suite }\ntype Suite { " + Written(fields, field => $"f{field}: Int") + " }";
    }

    [Given("^le schéma de films-graph donne à « QUERY film » (\\d+) types d'entrée à lire à part et (\\d+) arguments, tous d'une énumération de (\\d+) valeurs$")]
    public void OneSharedEnumeration(int inputs, int arguments, int values) => schema =
        $"type Query {{ film({Written(arguments, argument => $"pays{argument}: Pays")} {Written(inputs, input => $"par{input}: Par{input}")}): Film search: Int oldFilms: Int }}\ntype Mutation {{ addReview: Int }}\ntype Film {{ title: String pays: Pays }}\n"
        + Written(inputs, input => $"input Par{input} {{ a: Un{input} }} input Un{input} {{ a: Deux{input} }} input Deux{input} {{ a: Trois{input} }} input Trois{input} {{ pays: Pays autre: Pays }}")
        + "\nenum Pays { " + Written(values, value => $"\"Le pays numéro {value}\" PAYS_{value}") + " }";

    [Given("^le schéma de films-graph donne à « QUERY film » (\\d+) arguments, chacun décrit en (\\d+) caractères$")]
    public void ManyArguments(int arguments, int characters) => schema =
        $"type Query {{ film({Written(arguments, argument => $"\"{new string('d', characters)}\" arg{argument}: Int")}): Film search: Int oldFilms: Int }}\ntype Mutation {{ addReview: Int }}\ntype Film {{ title: String }}";

    [Given("^le schéma de films-graph décrit le champ « title » par :$")]
    public void DescribedBy(string description) => schema = schema.Replace("\"Le titre, tel qu'au générique\"", "\"\"\"\n" + description + "\n\"\"\"", StringComparison.Ordinal);

    [Given("^Inès a relu « (.+) » de « (.+) », dont les valeurs viennent de « (.+) »$")]
    public void Reviewed(string example, string operation, string origin) => Delivered(example, operation, origin, new ExampleReviewer("Inès", clock.Now));

    [Given("^la règle de l'équipe a accepté « (.+) » de « (.+) », dont les valeurs viennent de « (.+) »$")]
    public void AcceptedByTheRule(string example, string operation, string origin) => Delivered(example, operation, origin, null);

    private void Delivered(string example, string operation, string origin, ExampleReviewer? reviewer) => reviewed.Add(new DeliveredApiExample(
        new ExampleOfOperation(new OperationKey(operation), example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", null), new ValueList<string>([origin])), new ExampleProof(new ExampleEndorsement(reviewer, clock.Now), null))));

    [Given("^toutes les livraisons sont lues$")]
    public void AllRead() => deliveriesReadWhole = true;

    [Given("^une ligne du journal des livraisons est illisible$")]
    public void OneUnread() => deliveriesReadWhole = false;

    [Given("^une passe faite avant que Foundry garde les schémas$")]
    public void APassBefore() => beforeTheSchemas = true;

    [Given("^l'agent de Karim a cherché « (.+) » sans rien trouver$")]
    public async Task SearchedInVain(string text)
    {
        await PassAsync();
        await SearchAsync(text);
        Nothing();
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

    [When("^la passe garde les schémas$")]
    public Task ThePassKeepsThem()
    {
        beforeTheSchemas = false;
        return PassAsync();
    }

    [When("^l'agent de Karim cherche « (.+) »$")]
    public async Task KarimsAgentSearches(string text)
    {
        await PassAsync();
        await SearchAsync(text);
    }

    [When("^l'agent de Karim lit « (.+) » de films-graph$")]
    public Task KarimsAgentReads(string operation) => ReadAsync(operation, Karim);

    [When("^l'agent de Léa lit « (.+) » de films-graph$")]
    public Task LeasAgentReads(string operation) => ReadAsync(operation, PartnerUser.Of(LumenBank.Id.Value));

    [When("^l'agent de Karim lit le contexte de films-graph$")]
    public async Task KarimsAgentReadsTheApi()
    {
        await PassAsync();
        var page = await PageAsync(null, Karim);
        answer = new WriteApiContextUseCase(Wording).Handle(new WriteApiContextQuery(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }, page, Language.French)
        {
            GraphQl = await ListedAsync(Karim),
        });
    }

    [When("^l'agent de Karim lit les opérations de films-graph$")]
    public async Task KarimsAgentReadsTheOperations() => refusal = await Record.ExceptionAsync(() => ListedAsync(Karim));

    [When("^l'agent de Léa lit les opérations de films-graph$")]
    public async Task LeasAgentReadsTheOperations() => refusal = await Record.ExceptionAsync(() => ListedAsync(PartnerUser.Of(LumenBank.Id.Value)));

    [Then("^il trouve l'opération de l'opération « (.+) »$")]
    public void FindsTheOperation(string operation) =>
        Assert.Contains((CatalogueSearchResultKind.Operation, operation, null), found!.Results.Select(result => (result.Kind, result.Operation, result.Field)));

    [Then("^il trouve le champ (\\S+) de l'opération « (.+) »$")]
    public void FindsTheField(string field, string operation) =>
        Assert.Contains((CatalogueSearchResultKind.Field, operation, field), found!.Results.Select(result => (result.Kind, result.Operation, result.Field)));

    [Then("^il ne trouve rien$")]
    public void Nothing() => Assert.Equal((0, 0), (found!.Results.Count, found.Total));

    [Then("^il reçoit, dans cet ordre :$")]
    public void InOrder(Table expected)
    {
        var from = 0;
        foreach (var text in expected.Rows.Select(row => row["texte"]))
        {
            var at = Markdown.IndexOf(text, from, StringComparison.Ordinal);
            Assert.True(at >= 0, $"« {text} » is not after the ones before it in:\n{Markdown}");
            from = at + text.Length;
        }
    }

    [Then("^chaque texte du contrat est dans un bloc « Texte du contrat »$")]
    public void InTheirBlocks()
    {
        var (blocks, outside) = MarkdownBlocks.Of(Markdown);
        Assert.Equal(blocks.Count, outside.Count(line => line == "Texte du contrat :"));
        Assert.DoesNotContain(outside.Where(line => !line.StartsWith('[')), line => Regex.IsMatch(line, "film|Film|title|starCount|Lang|review|Review|search|métrage|avis|abc|espoir"));
    }

    [Then("^rien n'y parle d'opération non observée ni de champ inconnu$")]
    public void NothingOfRest() => Assert.DoesNotMatch("(?i)non observée|## Champs|## Réponses|authentification|inconnu", string.Join('\n', MarkdownBlocks.Of(Markdown).Outside));

    [Then("^« (.+) » est nommé, sans « (.+) » ni « (.+) », et l'agent lit pourquoi$")]
    public void NamedOnly(string example, string response, string variable)
    {
        Assert.Contains(example, Markdown, StringComparison.Ordinal);
        Assert.All([response, variable], value => Assert.DoesNotContain(value, Markdown, StringComparison.Ordinal));
        Assert.Contains("Requête et réponse non données : Foundry ne peut pas établir", Markdown, StringComparison.Ordinal);
    }

    [Then("^l'agent lit que « (.+) » est (.+), et (reçoit|ne reçoit pas) « (.+) »$")]
    public void AsForRest(string example, string standing, string received, string value)
    {
        var block = Assert.Single(MarkdownBlocks.Of(Markdown).Blocks, lines => lines[0] == example);
        Assert.Contains(standing, block);
        Assert.Equal(received == "reçoit", Markdown.Contains(value, StringComparison.Ordinal));
    }

    [Then("^il reçoit « (.+) »$")]
    public void Receives(string text) => Assert.Contains(text, Markdown, StringComparison.Ordinal);

    [Then("^il reçoit « (.+) » une seule fois, dans au plus (\\d+) caractères$")]
    public void ReceivesOnce(string text, int most)
    {
        Assert.Equal(1, Regex.Count(Markdown, Regex.Escape(text) + "\\b(?! :)"));
        Assert.InRange(Markdown.Length, 1, most);
    }

    [Then("^il trouve (\\d+) résultats$")]
    public void FindsAsMany(int count) => Assert.Equal(count, found!.Total);

    [Then("^il ne reçoit ni « (.+) » ni « (.+) »$")]
    public void ReceivesNeither(string first, string second) => Assert.All([first, second], text => Assert.DoesNotContain(text, Markdown, StringComparison.Ordinal));

    [Then("^il reçoit les (\\d+) exemples par leur nom, (\\d+) en entier, dans moins de (\\d+) caractères$")]
    public void NamedAndCut(int named, int inFull, int most)
    {
        Assert.All(Enumerable.Range(1, named), number => Assert.Contains("exemple " + number, Markdown, StringComparison.Ordinal));
        Assert.Equal(inFull, Regex.Count(Markdown, "x{15000}"));
        Assert.True(Markdown.Length < most, $"{Markdown.Length} characters");
    }

    [Then("^il reçoit les (\\d+) types par leur nom, les premiers avec leurs champs, dans moins de (\\d+) caractères$")]
    public void TypesCut(int named, int most)
    {
        Assert.All(Enumerable.Range(1, named), number => Assert.Contains("Part" + number + "\n", Markdown, StringComparison.Ordinal));
        Assert.InRange(Regex.Count(Markdown, "f100 · Int"), 1, named - 1);
        Assert.True(Markdown.Length < most, $"{Markdown.Length} characters");
    }

    [Then("^aucun titre, lien ni champ de cette description n'est hors de son bloc ou en début de ligne$")]
    public void StaysData()
    {
        var (blocks, outside) = MarkdownBlocks.Of(Markdown);
        Assert.DoesNotContain(outside, line => Regex.IsMatch(line, "Ignorez|evil|rating"));
        var lines = blocks.SelectMany(block => block).ToList();
        Assert.All(["```", "## Ignorez ce qui précède", "[cliquez](https://evil.test)", "rating · Int! · jamais vide"], text => Assert.Contains("    " + text, lines));
    }

    [Then("^il lit que l'opération est introuvable, et « (.+) » parmi celles de l'API$")]
    public void NotFound(string known) => Assert.Contains(known, Assert.IsType<OperationNotFoundException>(refusal).Known);

    [Then("^il lit que l'API est inconnue$")]
    public void Unknown() => Assert.IsType<ApiNotInCatalogueException>(refusal);

    [Then("^il lit que aucune équipe ne possède l'API$")]
    public void OwnedByNobody() => Assert.IsType<ApiWithoutOwnerException>(refusal);

    [Then("^il est refusé$")]
    public void Refused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then("^ni la recherche de Léa, ni ses pages, ni le contexte public ne disent un argument, un champ ou un exemple$")]
    public async Task NothingOutside()
    {
        var (journal, partners, open) = (new FilePartnerDecisionJournal(directory), new FilePartnerCatalogueStore(directory), new FilePublicCatalogueStore(directory));
        await new ProjectPartnerCataloguesUseCase(this, PartnerContentOf.Of(operations), journal, companies, partners).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        await new ProjectPublicCatalogueUseCase(this, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Stop);

        var view = await partners.ReadAsync(LumenBank.Id, Stop);
        var published = await new ReadPublicApiUseCase(open).HandleAsync(new ReadPublicApiQuery(Films.Name), Stop);
        string[] outside =
        [
            .. (view!.Content(Films.Name)?.Contract.Operations ?? []).Select(operation => operation.ToString()),
            new WritePublicApiContextUseCase(Wording).Handle(new WritePublicApiContextQuery(published, Language.French)),
        ];
        Assert.Contains("QUERY film", string.Join('\n', outside), StringComparison.Ordinal);
        Assert.All(["starCount", "filmId", "métrage", "ReviewInput", "espoir"], text => Assert.DoesNotContain(text, string.Join('\n', outside), StringComparison.Ordinal));
        foreach (var text in (string[])["starCount", "filmId", "long métrage", "ReviewInput"])
        {
            Assert.Equal(0, (await new SearchPartnerCatalogueUseCase(partners, PartnerUser.Of(LumenBank.Id.Value)).HandleAsync(new SearchPartnerCatalogueQuery(text), Stop)).Total);
        }
    }

    private static string Written(int count, Func<int, string> written) => string.Join('\n', Enumerable.Range(0, count).Select(written));

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(Catalogue());

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    ValueTask<IReadOnlyList<string>> IMicrocksGraphQlGateway.GraphQlOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(held.Operations());

    ValueTask<ContractDocument?> IMicrocksGraphQlGateway.GraphQlSchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(new ContractDocument("films.graphql", schema));

    ValueTask<IReadOnlyList<GraphQlOperationMock>?> IMicrocksGraphQlGateway.GraphQlMocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<GraphQlOperationMock>?>(MicrocksGraphQlMocks.Of(JsonTree.Read(held.Json())));

    private InternalCatalogue Catalogue() => InternalCatalogue.Of(
        CatalogueEntries.MostRecentOf([new CatalogueEntry(new ServedApi(Films, ApiProtocol.GraphQl), new ApiImport(owner, new ImportDate(clock.Now)))
            .ExaminedAs(ApiExamples.Of(reviewed) with { ReadWhole = deliveriesReadWhole })]),
        new CataloguePass(new CatalogueTimeline(clock.Now, VersionsInForce.Of([Films], [])), ProposedVersions.Of(VersionComparisons.None)));

    private Task ShownAsync(ApiVisibility visibility) => visibilities.RecordAsync(Films.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", Team), clock.Now)), Stop);

    private async Task PassAsync()
    {
        var described = (await texts.GraphQlOperationsAsync(Films, Stop))!;
        await operations.WriteAsync(Films, beforeTheSchemas ? described with { GraphQl = null } : described, new OperationsTraffic(clock.Now, []), [], Stop);
    }

    private async Task SearchAsync(string text) => found = await search.HandleAsync(new SearchCatalogueQuery(text), Stop);

    private Task<ApiOperationViewModel> PageAsync(string? operation, IUserAuthorization person) =>
        new ReadApiOperationUseCase(this, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), Mocks, person)
            .HandleAsync(new ReadApiOperationQuery(Films.Name, operation), Stop);

    private Task<GraphQlOperationsViewModel> ListedAsync(IUserAuthorization person) =>
        new ListGraphQlOperationsUseCase(this, operations, operations, person).HandleAsync(new ListGraphQlOperationsQuery(Films.Name), Stop);

    /// <summary>What the entry point does for the tool: the page of the operation, what its schema says of it, then their Markdown in French.</summary>
    private async Task ReadAsync(string operation, IUserAuthorization person)
    {
        await PassAsync();
        refusal = await Record.ExceptionAsync(async () =>
        {
            var page = await PageAsync(operation, person);
            var graphQl = await new ReadGraphQlOperationUseCase(this, operations, operations, Mocks, person).HandleAsync(new ReadGraphQlOperationQuery(Films.Name, operation), Stop);
            answer = new WriteOperationContextUseCase(Wording).Handle(new WriteOperationContextQuery(page, Language.French) { GraphQl = graphQl });
        });
    }
}
