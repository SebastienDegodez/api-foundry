// Bindings of channel-context.feature, at the use-case level: what Microcks holds of orders-events is kept by the real pass in the real store
// of files, then searched, and written in Markdown as the entry point does for the tool get_operation of API Foundry MCP: the page of the
// operation, its channel, then their Markdown; the views of the partners and of the public are written by their own passes.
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
using Foundry.UnitTest.AgentCards;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Visibility;
using Reqnroll;

namespace Foundry.UnitTest.ChannelContexts;

[Binding]
[Scope(Tag = "channel-context")]
public sealed class ChannelContextSteps : IDisposable, IKeptCatalogueGateway, IDesignEventOperations, IMicrocksEventContractsGateway, IMicrocksEventMocksGateway
{
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.0.0");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout-team");
    private static readonly MessagesOperationContextWording Wording = new();

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-channel-contexts-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly Dictionary<string, EventOperationMock> mocks = new[] { "SUBSCRIBE orders/created", "SUBSCRIBE orders/{region}/payments", "PUBLISH orders/cancel" }
        .ToDictionary(operation => operation, operation => new EventOperationMock(operation, 0, [], []));
    private readonly List<DeliveredApiExample> reviewed = [];
    private readonly FileApiOperationsStore operations;
    private readonly FileVisibilityJournal visibilities;
    private readonly TextsWithEventMocks texts;
    private readonly SearchCatalogueUseCase search;
    private EventMockComponent component = new(true, [3, 10, 30], []);
    private ApiOwner owner = ApiOwner.Of([Team]);
    private string contract = string.Empty;
    private bool beforeTheChannels;
    private CatalogueSearchViewModel? found;
    private string? answer;
    private Exception? refusal;

    public ChannelContextSteps()
    {
        operations = new FileApiOperationsStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        texts = new TextsWithEventMocks(
            new TextsWithEventContracts(
                new PublishedContractTexts(new ImportedContractTextsOfDesign(new CatalogueSources()), new ContractOperationsDescriptions(new YamlContractDescriptions()), this),
                new EventContractsOfDesign(this),
                new ContractChannelsDescriptions(new YamlChannelDescriptions())),
            new EventMocksOfDesign(this));
        search = new SearchCatalogueUseCase(this, SearchedIn.Of(operations, operations), NoAgentCards.Instance, new AgentCardReader(), Karim);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private string Markdown => refusal is null ? answer! : throw refusal;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^orders-events 1\.0\.0, API Événements de payments-team, dont Microcks tient le contrat :$")]
    public void TheContract(string text) => contract = text;

    [Given("^Microcks tient pour orders-events un texte qui n'est pas un contrat AsyncAPI$")]
    public void AnotherText() => contract = "openapi: 3.1.0";

    [Given("^Microcks tient pour « (.+) » les exemples :$")]
    public void TheExamples(string operation, Table held) => Hold(operation, held.Rows.Select(row => new EventMockExample(
        row["exemple"], [.. row["en-têtes"].Split(", ", StringSplitOptions.RemoveEmptyEntries).Select(header => KeyValuePair.Create(header.Split(": ")[0], header.Split(": ")[1]))], row["contenu"])
    {
        Channel = operation.Split(' ')[1],
        OfContract = row["origine"] == "contrat",
    }));

    [Given("^Microcks tient pour « (.+) » (\\d+) exemples du contrat, de (\\d+) caractères chacun$")]
    public void LongExamples(string operation, int count, int characters) => Hold(operation, Enumerable.Range(1, count).Select(number =>
        new EventMockExample("exemple " + number, [], new string('x', characters)) { Channel = operation.Split(' ')[1], OfContract = true }));

    [Given("^Microcks envoie les messages d'orders-events toutes les (\\d+) secondes sur (\\S+), au broker « (.+) »$")]
    public void Sends(int seconds, string protocol, string broker)
    {
        component = component with { Brokers = [new EventMockBroker(protocol, broker)] };
        foreach (var operation in mocks.Keys.ToList())
        {
            mocks[operation] = mocks[operation] with { EverySeconds = seconds, Protocols = [protocol] };
        }
    }

    [Given("^Microcks n'a pas de composant asynchrone$")]
    public void NoComponent() => component = component with { Enabled = false };

    [Given("^Inès a relu « (.+) » de « (.+) », dont les valeurs viennent de « (.+) »$")]
    public void Reviewed(string example, string operation, string origin) => Delivered(example, operation, origin, new ExampleReviewer("Inès", clock.Now));

    [Given("^la règle de l'équipe a accepté « (.+) » de « (.+) », dont les valeurs viennent de « (.+) »$")]
    public void AcceptedByTheRule(string example, string operation, string origin) => Delivered(example, operation, origin, null);

    private void Delivered(string example, string operation, string origin, ExampleReviewer? reviewer) => reviewed.Add(new DeliveredApiExample(
        new ExampleOfOperation(new OperationKey(operation), example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", null), new ValueList<string>([origin])), new ExampleProof(new ExampleEndorsement(reviewer, clock.Now), null))));

    [Given("^une passe faite avant que Foundry garde les canaux$")]
    public void APassBefore() => beforeTheChannels = true;

    [Given("^l'agent de Karim a cherché « (.+) » sans rien trouver$")]
    public async Task SearchedInVain(string text)
    {
        await PassAsync();
        await SearchAsync(text);
        Nothing();
    }

    [Given("^orders-events est privée à payments-team$")]
    public Task Private() => ShownAsync(ApiVisibility.Private);

    [Given("^orders-events n'a pas de propriétaire$")]
    public void Unowned() => owner = ApiOwner.Common();

    [Given("^orders-events est publique, et ouverte à Lumen Bank$")]
    public async Task OpenToTheOutside()
    {
        await ShownAsync(ApiVisibility.Public);
        await new DecidePartnerOpeningUseCase(this, companies, new FilePartnerDecisionJournal(directory), clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Orders.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [When("^la passe garde les canaux$")]
    public Task ThePassKeepsThem()
    {
        beforeTheChannels = false;
        return PassAsync();
    }

    [When("^l'agent de Karim cherche « (.+) »$")]
    public async Task KarimsAgentSearches(string text)
    {
        await PassAsync();
        await SearchAsync(text);
    }

    [When("^l'agent de Karim lit « (.+) » d'orders-events$")]
    public Task KarimsAgentReads(string operation) => ReadAsync(operation, Karim);

    [When("^l'agent de Léa lit « (.+) » d'orders-events$")]
    public Task LeasAgentReads(string operation) => ReadAsync(operation, PartnerUser.Of(LumenBank.Id.Value));

    [When("^l'agent de Karim lit le contexte d'orders-events$")]
    public async Task KarimsAgentReadsTheApi()
    {
        await PassAsync();
        var page = await PageAsync(null, Karim);
        answer = new WriteApiContextUseCase(Wording).Handle(new WriteApiContextQuery(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }, page, Language.French)
        {
            Channels = await ChannelsAsync(Karim),
        });
    }

    [When("^l'agent de Karim lit les canaux d'orders-events$")]
    public async Task KarimsAgentReadsTheChannels() => refusal = await Record.ExceptionAsync(() => ChannelsAsync(Karim));

    [When("^l'agent de Léa lit les canaux d'orders-events$")]
    public async Task LeasAgentReadsTheChannels() => refusal = await Record.ExceptionAsync(() => ChannelsAsync(PartnerUser.Of(LumenBank.Id.Value)));

    [Then("^il trouve l'opération du canal « (.+) »$")]
    public void FindsTheOperation(string operation) =>
        Assert.Contains((CatalogueSearchResultKind.Operation, operation, null), found!.Results.Select(result => (result.Kind, result.Operation, result.Field)));

    [Then("^il trouve le champ (\\S+) du canal « (.+) »$")]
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
        Assert.DoesNotContain(outside, line => Regex.IsMatch(line, "orders|OrderCreated|Commande|stock|orderId|totalAmount|correlationId|ord_|acme|kafka"));
    }

    [Then("^rien n'y parle de requête, de réponse ou d'opération non observée$")]
    public void NothingOfAnExchange() => Assert.DoesNotMatch("(?i)requête|réponse|non observée|adresse du mock", string.Join('\n', MarkdownBlocks.Of(Markdown).Outside));

    [Then("^« (.+) » est nommé, sans « (.+) », et l'agent lit pourquoi$")]
    public void NamedOnly(string example, string value)
    {
        Assert.Contains(example, Markdown, StringComparison.Ordinal);
        Assert.DoesNotContain(value, Markdown, StringComparison.Ordinal);
        Assert.Contains("En-têtes et contenu non donnés : Foundry ne peut pas établir", Markdown, StringComparison.Ordinal);
    }

    [Then("^l'agent lit que « (.+) » est relu, et (reçoit|ne reçoit pas) « (.+) »$")]
    public void AsForRest(string example, string received, string value)
    {
        var block = Assert.Single(MarkdownBlocks.Of(Markdown).Blocks, lines => lines[0] == example);
        Assert.Contains("relu", block);
        Assert.Equal(received == "reçoit", Markdown.Contains(value, StringComparison.Ordinal));
    }

    [Then("^il reçoit « (.+) »$")]
    public void Receives(string text) => Assert.Contains(text, Markdown, StringComparison.Ordinal);

    [Then("^il ne reçoit ni « (.+) » ni « (.+) »$")]
    public void ReceivesNeither(string first, string second) => Assert.All([first, second], text => Assert.DoesNotContain(text, Markdown, StringComparison.Ordinal));

    [Then("^il reçoit les (\\d+) exemples par leur nom, (\\d+) en entier, dans moins de (\\d+) caractères$")]
    public void NamedAndCut(int named, int inFull, int most)
    {
        Assert.All(Enumerable.Range(1, named), number => Assert.Contains("exemple " + number, Markdown, StringComparison.Ordinal));
        Assert.Equal(inFull, Regex.Count(Markdown, "x{15000}"));
        Assert.True(Markdown.Length < most, $"{Markdown.Length} characters");
    }

    [Then("^il lit que l'opération est introuvable, et « (.+) » parmi celles de l'API$")]
    public void NotFound(string known) => Assert.Contains(known, Assert.IsType<OperationNotFoundException>(refusal).Known);

    [Then("^aucune adresse ne porte le nom d'un canal dans son chemin$")]
    public void NoNameInAPath() => Assert.DoesNotMatch(@"\]\([^)?]*(%2F|/operations/)", Markdown);

    [Then("^il lit que l'API est inconnue$")]
    public void Unknown() => Assert.IsType<ApiNotInCatalogueException>(refusal);

    [Then("^il lit que aucune équipe ne possède l'API$")]
    public void OwnedByNobody() => Assert.IsType<ApiWithoutOwnerException>(refusal);

    [Then("^il est refusé$")]
    public void Refused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then("^ni la recherche de Léa, ni ses pages, ni le contexte public ne disent un message, un champ ou un topic$")]
    public async Task NothingOutside()
    {
        var (journal, partners, open) = (new FilePartnerDecisionJournal(directory), new FilePartnerCatalogueStore(directory), new FilePublicCatalogueStore(directory));
        await new ProjectPartnerCataloguesUseCase(this, PartnerContentOf.Of(operations), journal, companies, partners).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        await new ProjectPublicCatalogueUseCase(this, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Stop);

        var view = await partners.ReadAsync(LumenBank.Id, Stop);
        var published = await new ReadPublicApiUseCase(open).HandleAsync(new ReadPublicApiQuery(Orders.Name), Stop);
        string[] outside =
        [
            .. (view!.Content(Orders.Name)?.Contract.Operations ?? []).Select(operation => operation.ToString()),
            new WritePublicApiContextUseCase(Wording).Handle(new WritePublicApiContextQuery(published, Language.French)),
        ];
        Assert.Contains("SUBSCRIBE orders/created", string.Join('\n', outside), StringComparison.Ordinal);
        Assert.All(["OrderCreated", "Commande créée", "totalAmount", "correlationId", "ordersevents", "Sens"], text => Assert.DoesNotContain(text, string.Join('\n', outside), StringComparison.Ordinal));
        foreach (var text in (string[])["totalAmount", "Commande créée", "correlationId"])
        {
            Assert.Equal(0, (await new SearchPartnerCatalogueUseCase(partners, PartnerUser.Of(LumenBank.Id.Value)).HandleAsync(new SearchPartnerCatalogueQuery(text), Stop)).Total);
        }
    }

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(InternalCatalogue.Of(
        CatalogueEntries.MostRecentOf([new CatalogueEntry(new ServedApi(Orders, ApiProtocol.Events), new ApiImport(owner, new ImportDate(clock.Now))).ExaminedAs(ApiExamples.Of(reviewed))]),
        new CataloguePass(new CatalogueTimeline(clock.Now, VersionsInForce.Of([Orders], [])), ProposedVersions.Of(VersionComparisons.None))));

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    ValueTask<IReadOnlyList<string>> IDesignEventOperations.OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<string>>([.. mocks.Keys]);

    ValueTask<ContractDocument?> IMicrocksEventContractsGateway.EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(new ContractDocument("asyncapi.yaml", contract));

    ValueTask<EventMocks?> IMicrocksEventMocksGateway.MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<EventMocks?>(new EventMocks(component, [.. mocks.Values]));

    private void Hold(string operation, IEnumerable<EventMockExample> examples) => mocks[operation] = mocks[operation] with { Examples = [.. examples] };

    private Task ShownAsync(ApiVisibility visibility) => visibilities.RecordAsync(Orders.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", Team), clock.Now)), Stop);

    private async Task PassAsync()
    {
        var described = (await texts.EventOperationsAsync(Orders, Stop))!;
        await operations.WriteAsync(Orders, beforeTheChannels ? described with { Channels = null } : described, new OperationsTraffic(clock.Now, []), [], Stop);
    }

    private async Task SearchAsync(string text) => found = await search.HandleAsync(new SearchCatalogueQuery(text), Stop);

    private Task<ApiOperationViewModel> PageAsync(string? operation, IUserAuthorization person) =>
        new ReadApiOperationUseCase(this, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), new Uri("https://mocks.acme.test"), person)
            .HandleAsync(new ReadApiOperationQuery(Orders.Name, operation), Stop);

    private Task<IReadOnlyList<EventChannelViewModel>> ChannelsAsync(IUserAuthorization person) =>
        new ListEventChannelsUseCase(this, operations, operations, person).HandleAsync(new ListEventChannelsQuery(Orders.Name), Stop);

    /// <summary>What the entry point does for the tool: the page of the operation, its channel, then their Markdown in French.</summary>
    private async Task ReadAsync(string operation, IUserAuthorization person)
    {
        await PassAsync();
        refusal = await Record.ExceptionAsync(async () =>
        {
            var page = await PageAsync(operation, person);
            var channel = await new ReadEventChannelUseCase(this, operations, operations, new Uri("https://mocks.acme.test"), person).HandleAsync(new ReadEventChannelQuery(Orders.Name, operation), Stop);
            answer = new WriteOperationContextUseCase(Wording).Handle(new WriteOperationContextQuery(page, Language.French) { Channel = channel });
        });
    }
}
