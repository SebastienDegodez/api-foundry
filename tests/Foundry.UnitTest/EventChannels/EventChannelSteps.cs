// Bindings of event-channel.feature, at the use-case level: the AsyncAPI contract Microcks holds is described by Contract governance,
// kept by the real store of files beside the catalogue of the pass, then read by Karim (ReadEventChannelUseCase, ReadApiOperationUseCase,
// DownloadContractUseCase); the views of the partners and of the public are written by their own passes, in the same directory.
using System.Globalization;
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

namespace Foundry.UnitTest.EventChannels;

[Binding]
[Scope(Tag = "event-channel")]
public sealed class EventChannelSteps : IDisposable, IKeptCatalogueGateway, IDesignEventOperations, IMicrocksEventContractsGateway
{
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.0.0");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout-team");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-channels-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly List<string> served =
    [
        "SUBSCRIBE orders/created", "SUBSCRIBE orders/{region}/updated", "SUBSCRIBE orders/payments", "PUBLISH orders/cancel", "SUBSCRIBE orders/stock",
        "SUBSCRIBE orders/shipping", "SUBSCRIBE orders/elsewhere", "SUBSCRIBE orders/silent", "SUBSCRIBE orders/lost", "SUBSCRIBE orders/remote", "SEND sendCreated", "RECEIVE receiveAll",
    ];

    private readonly FileApiOperationsStore operations;
    private readonly FileVisibilityJournal visibilities;
    private readonly TextsWithEventContracts texts;
    private ApiOwner owner = ApiOwner.Of([Team]);
    private string? contract;
    private bool beforeTheChannels;
    private EventChannelViewModel? opened;
    private DownloadedContract? file;
    private Exception? refusal;

    public EventChannelSteps()
    {
        operations = new FileApiOperationsStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        texts = new TextsWithEventContracts(
            new PublishedContractTexts(new ImportedContractTextsOfDesign(new CatalogueSources()), new ContractOperationsDescriptions(new YamlContractDescriptions()), this),
            new EventContractsOfDesign(this),
            new ContractChannelsDescriptions(new YamlChannelDescriptions()));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private EventChannelViewModel Page => refusal is null ? opened! : throw refusal;

    private CatalogueChannel Channel => Page.Channel ?? throw new InvalidOperationException($"The channel is not read: {Page.Reading}.");

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^orders-events 1\.0\.0, API Événements de payments-team, dont Microcks tient le contrat :$")]
    public void TheContract(string text) => contract = text;

    [Given("^Microcks tient pour orders-events un texte qui n'est pas un contrat AsyncAPI$")]
    public void AnotherText() => contract = "openapi: 3.1.0";

    [Given("^Microcks sert orders-events sans tenir son contrat$")]
    public void NoContract() => contract = null;

    [Given("^Microcks sert aussi « (.+) » pour orders-events$")]
    public void AlsoServed(string operation) => served.Add(operation);

    [Given("^une passe faite avant que Foundry garde les canaux$")]
    public void APassBefore() => beforeTheChannels = true;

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

    [When("^Karim ouvre le canal « (.+) »$")]
    public Task KarimOpens(string operation) => OpenAsync(Orders.Name, operation, Karim);

    [When("^Léa, de Lumen Bank, ouvre le canal « (.+) »$")]
    public Task LeaOpens(string operation) => OpenAsync(Orders.Name, operation, PartnerUser.Of(LumenBank.Id.Value));

    [When("^Karim télécharge le contrat d'orders-events$")]
    public async Task KarimDownloads()
    {
        await PassAsync();
        file = await new DownloadContractUseCase(this, texts, new EventContractTexts(new EventContractsOfDesign(this)), new NoOtherContractTexts(), Karim).HandleAsync(new DownloadContractQuery(Orders.Name), Stop);
    }

    [Then("^le canal (\\S+) (annonce « .+ »|n'annonce rien), et l'API (envoie|reçoit)$")]
    public void TheChannelSays(string address, string announced, string direction)
    {
        Assert.Equal(ChannelReading.Read, Page.Reading);
        Assert.Equal((address, direction == "envoie" ? "sends" : "receives"), (Channel.Address, Channel.Direction));
        Assert.Equal(announced, Channel.Description is { } description ? $"annonce « {description} »" : "n'annonce rien");
    }

    [Then("^l'opération dit « (.+) »$")]
    public void TheOperationSays(string purpose) => Assert.Equal(purpose, Channel.Purpose);

    [Then(@"^le message (\S+), « (.+) », dit « (.+) », en (\S+)$")]
    public void TheMessageSays(string name, string title, string description, string type)
    {
        var message = Message(name);
        Assert.Equal((title, description, type), (message.Title, message.Description, message.ContentType));
    }

    [Then("^son contenu, objet, a les champs :$")]
    public void ItsFields(Table expected)
    {
        var payload = Assert.Single(Channel.Messages).Payload;
        Assert.Equal("object", payload.Type?.Kind);
        AssertFields(expected, payload.Fields);
    }

    [Then(@"^le message (\S+) est une liste, dont chaque élément a les champs :$")]
    public void TheFieldsOfAnItem(string name, Table expected)
    {
        var payload = Message(name).Payload;
        Assert.Equal(("array", "object"), (payload.Type?.Kind, payload.Type?.Items));
        AssertFields(expected, payload.Fields);
    }

    [Then("^ses en-têtes sont à part :$")]
    public void ItsHeaders(Table expected)
    {
        var message = Assert.Single(Channel.Messages);
        AssertFields(expected, message.Headers!.Fields);
        Assert.Empty(message.Payload.Fields.Select(field => field.Name).Intersect(message.Headers.Fields.Select(field => field.Name)));
    }

    [Then("^Karim choisit parmi les messages « (.+) »$")]
    public void TheMessages(string names) => Assert.Equal(names, string.Join(", ", Channel.Messages.Select(message => message.Name)));

    [Then(@"^le message (\S+) a le champ (\S+)$")]
    public void TheMessageHas(string name, string field) => Assert.Equal(field, Assert.Single(Message(name).Payload.Fields).Name);

    [Then(@"^il lit le paramètre (\S+), (.+), parmi « (.+) »$")]
    public void TheParameter(string name, string meaning, string values)
    {
        var parameter = Assert.Single(Channel.Parameters);
        Assert.Equal((name, "string", meaning), (parameter.Name, parameter.Type.Kind, parameter.Meaning?.Description));
        Assert.Equal(values, string.Join(", ", parameter.Rules.Values));
    }

    [Then("^il lit où se connecter :$")]
    public void TheServers(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["serveur"], row["adresse"], row["protocole"], row["authentification"])),
        Page.Servers.Select(server => (server.Name, server.Address!, server.Protocol!, Told(server.Access))));

    [Then("^il reçoit « (.+) », identique au contrat que Microcks tient$")]
    public void HeReceives(string name) => Assert.Equal((name, contract), (file!.Name, file.Text));

    [Then("^la page d'orders-events propose de le télécharger$")]
    public async Task ThePageOffersIt() => Assert.True((await ApiPageAsync(null)).Downloadable);

    [Then(@"^le contenu du message (\S+) est en (\S+), sans champ$")]
    public void InAnotherLanguage(string name, string format)
    {
        var payload = Message(name).Payload;
        Assert.Equal((true, format), (payload.Readable, payload.Format));
        Assert.Empty(payload.Fields);
    }

    [Then(@"^le contenu du message (\S+) n'a pas pu être lu, sans champ$")]
    public void Unread(string name)
    {
        var payload = Message(name).Payload;
        Assert.False(payload.Readable);
        Assert.Empty(payload.Fields);
    }

    [Then("^le canal ne décrit aucun message$")]
    public void NoMessage() => Assert.Empty(Channel.Messages);

    [Then("^il lit que le canal nomme les serveurs « (.+) », que le contrat ne déclare pas$")]
    public void UndeclaredServers(string names)
    {
        Assert.Equal(names, string.Join(", ", Channel.Servers!));
        Assert.Empty(Page.Servers);
    }

    [Then("^la page dit que le contrat place ce canal ailleurs, sans message ni serveur$")]
    public void Elsewhere()
    {
        Assert.True(Channel.Unresolved);
        Assert.Empty(Channel.Messages);
        Assert.Empty(Page.Servers);
    }

    [Then("^la page dit que le contrat place ailleurs le serveur « (.+) », et lui seul$")]
    public void ServerElsewhere(string name)
    {
        var server = Assert.Single(Page.Servers, one => one.Unresolved);
        Assert.Equal((name, null, null, null), (server.Name, server.Address, server.Protocol, server.Access));
        Assert.Equal(2, Page.Servers.Count);
    }

    [Then(@"^les en-têtes du message (\S+) n'ont pas pu être tous lus$")]
    public void HeadersUnread(string name) => Assert.False(Message(name).Headers!.Readable);

    [Then("^ni le contexte d'orders-events ni celui de cette opération ne parlent de mock$")]
    public async Task NoMockInMarkdown()
    {
        var wording = new MessagesOperationContextWording();
        var api = new WriteApiContextUseCase(wording).Handle(new WriteApiContextQuery(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }, await ApiPageAsync(null), Language.French));
        var operation = new WriteOperationContextUseCase(wording).Handle(new WriteOperationContextQuery(await ApiPageAsync(Page.Operation), Language.French));
        Assert.All([api, operation], context => Assert.DoesNotMatch("(?i)mock|microcks", context));
        Assert.Contains("SUBSCRIBE orders/created", operation, StringComparison.Ordinal);
    }

    [Then("^la page dit que le contrat est illisible, sans message ni serveur$")]
    public void Unreadable() => AssertWithout(ChannelReading.Unreadable);

    [Then("^la page dit que le contrat ne décrit pas ce canal$")]
    public void Undescribed() => AssertWithout(ChannelReading.Undescribed);

    [Then("^la page dit que la prochaine passe lira le canal$")]
    public void Awaited() => AssertWithout(ChannelReading.Awaited);

    [Then("^il lit que l'opération est introuvable, et celles que l'API sert$")]
    public void NotFound() => Assert.Equal(served, Assert.IsType<OperationNotFoundException>(refusal).Known);

    [Then("^il reçoit la même réponse que pour une API qui n'existe pas$")]
    public async Task AsForAnUnknownApi()
    {
        var hidden = Assert.IsType<ApiNotInCatalogueException>(refusal);
        await OpenAsync(new ApiName("acme-inexistante"), "SUBSCRIBE orders/created", Karim);
        Assert.Equal(Assert.IsType<ApiNotInCatalogueException>(refusal).Message, hidden.Message);
    }

    [Then("^il lit qu'aucune équipe ne possède l'API$")]
    public void OwnedByNobody() => Assert.IsType<ApiWithoutOwnerException>(refusal);

    [Then("^elle est refusée$")]
    public void ThePartnerIsRefused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then("^ni la page de Léa ni la page publique ne disent un champ, un message ou un serveur du contrat$")]
    public async Task NothingOutside()
    {
        var (journal, before) = (new FilePartnerDecisionJournal(directory), Files());
        var (partners, open) = (new FilePartnerCatalogueStore(directory), new FilePublicCatalogueStore(directory));
        await new ProjectPartnerCataloguesUseCase(this, PartnerContentOf.Of(operations), journal, companies, partners).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        await new ProjectPublicCatalogueUseCase(this, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Stop);

        var views = string.Join('\n', Files().Except(before).Select(File.ReadAllText));
        Assert.Contains("SUBSCRIBE orders/created", views, StringComparison.Ordinal);
        Assert.All(["orderId", "OrderCreated", "correlationId", "broker.", "scramSha512", "Une commande vient"], secret => Assert.DoesNotContain(secret, views, StringComparison.Ordinal));
        Assert.All(["Channels", "EventContractHeld"], kept => Assert.DoesNotContain(kept, views, StringComparison.OrdinalIgnoreCase));
    }

    [Then("^la page d'orders-events ne donne ni adresse de mock ni essai$")]
    public async Task NoMock()
    {
        var page = await ApiPageAsync(Page.Operation);
        Assert.Null(page.MockAddress);
        Assert.Null(page.Operation!.Trial);
    }

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(InternalCatalogue.Of(
        CatalogueEntries.MostRecentOf([new CatalogueEntry(new ServedApi(Orders, new ApiProtocol("EVENT")), new ApiImport(owner, new ImportDate(clock.Now)))]),
        new CataloguePass(new CatalogueTimeline(clock.Now, VersionsInForce.Of([Orders], [])), ProposedVersions.Of(VersionComparisons.None))));

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    ValueTask<IReadOnlyList<string>> IDesignEventOperations.OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<string>>(served);

    ValueTask<ContractDocument?> IMicrocksEventContractsGateway.EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(contract is null ? null : new ContractDocument("asyncapi.yaml", contract));

    private Task ShownAsync(ApiVisibility visibility) => visibilities.RecordAsync(Orders.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", Team), clock.Now)), Stop);

    private async Task PassAsync()
    {
        var described = (await texts.EventOperationsAsync(Orders, Stop))!;
        await operations.WriteAsync(Orders, beforeTheChannels ? described with { Channels = null } : described, new OperationsTraffic(clock.Now, []), [], Stop);
    }

    private async Task OpenAsync(ApiName api, string operation, IUserAuthorization person)
    {
        await PassAsync();
        refusal = await Record.ExceptionAsync(async () => opened = await new ReadEventChannelUseCase(this, operations, operations, null, person).HandleAsync(new ReadEventChannelQuery(api, operation), Stop));
    }

    private Task<ApiOperationViewModel> ApiPageAsync(string? operation) =>
        new ReadApiOperationUseCase(this, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), new Uri("https://mocks.acme.test"), Karim)
            .HandleAsync(new ReadApiOperationQuery(Orders.Name, operation), Stop);

    private CatalogueMessage Message(string name) => Assert.Single(Channel.Messages, message => message.Name == name);

    private string[] Files() => Directory.GetFiles(directory, "*", SearchOption.AllDirectories);

    private void AssertWithout(ChannelReading reading)
    {
        Assert.Equal((reading, null), (Page.Reading, Page.Channel));
        Assert.Empty(Page.Servers);
    }

    private static string Told(CatalogueAccess? access) => access switch
    {
        null => "non dite",
        { Security.Count: 0 } => "aucune",
        _ => string.Join(" ou ", access.Security),
    };

    private static void AssertFields(Table expected, IReadOnlyList<CatalogueField> fields) => Assert.Equal(
        expected.Rows.Select(row => (row["nom"], row["type"], row["requis"], row["règle"], row["sens"])),
        fields.Select(field => (field.Name, (field.Type.Kind + " " + field.Type.Format).Trim(), field.Required ? "oui" : "non", Rule(field.Rules), field.Meaning?.Description ?? string.Empty)));

    private static string Rule(CatalogueFieldRules rules) =>
        rules is { Minimum: { } minimum, Maximum: { } maximum } ? string.Create(CultureInfo.InvariantCulture, $"de {minimum.Value} à {maximum.Value}") : string.Empty;
}
