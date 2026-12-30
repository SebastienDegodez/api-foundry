// Bindings of event-mock.feature, at the use-case level: what Microcks tells of the mock of orders-events is published by Test design, kept by
// the real pass (ProjectApiOperationsUseCase) in the real store of files, then read by Karim (ReadEventChannelUseCase); the views of the
// partners and of the public are written by their own passes, in the same directory.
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
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Visibility;
using Reqnroll;

namespace Foundry.UnitTest.ChannelMocks;

[Binding]
[Scope(Tag = "event-mock")]
public sealed class EventMockSteps : IDisposable, IKeptCatalogueGateway, IDesignEventOperations, IMicrocksEventContractsGateway, IMicrocksEventMocksGateway
{
    private const string Created = "SUBSCRIBE orders/created";
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.0.0");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly SignedInUser Karim = SignedInUser.MemberOf("checkout-team");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-event-mocks-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly Dictionary<string, EventOperationMock> mocks = [];
    private readonly List<DeliveredApiExample> reviewed = [];
    private readonly FileApiOperationsStore operations;
    private readonly FileVisibilityJournal visibilities;
    private readonly TextsWithEventMocks texts;
    private EventMockComponent component = new(true, [3, 10, 30], []);
    private Uri? console = new("https://mocks.acme.test");
    private string contract = string.Empty;
    private bool beforeTheMocks;
    private bool stopped;
    private EventChannelViewModel? opened;
    private Exception? refusal;

    public EventMockSteps()
    {
        operations = new FileApiOperationsStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        texts = new TextsWithEventMocks(
            new TextsWithEventContracts(
                new PublishedContractTexts(new ImportedContractTextsOfDesign(new CatalogueSources()), new ContractOperationsDescriptions(new YamlContractDescriptions()), this),
                new EventContractsOfDesign(this),
                new ContractChannelsDescriptions(new YamlChannelDescriptions())),
            new EventMocksOfDesign(this));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private EventChannelViewModel Page => refusal is null ? opened! : throw refusal;

    private EventMockViewModel Mock => Page.Mock ?? throw new InvalidOperationException("The mock of the channel is not known.");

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

    [Given("^Microcks tient pour « (.+) » (\\d+) exemples$")]
    public void ManyExamples(string operation, int count) =>
        Hold(operation, Enumerable.Range(1, count).Select(number => new EventMockExample("exemple " + number, [], "{}") { Channel = operation.Split(' ')[1] }));

    [Given("^Microcks tient pour « (.+) » un seul exemple, de (\\d+) caractères$")]
    public void AHugeExample(string operation, int characters) =>
        Hold(operation, [new EventMockExample("commande géante", [], new string('x', characters)) { Channel = operation.Split(' ')[1] }]);

    [Given("^Microcks tient pour « (.+) » (\\d+) exemples, chacun sur son canal$")]
    public void EachOnItsChannel(string operation, int count) =>
        Hold(operation, Enumerable.Range(1, count).Select(number => new EventMockExample("exemple " + number, [], "{}") { Channel = "orders/" + number }));

    [Given("^Microcks envoie les messages d'orders-events toutes les (\\d+) secondes sur (\\S+), au broker « (.+) »$")]
    public void Sends(int seconds, string protocol, string broker)
    {
        component = component with { Brokers = [new EventMockBroker(protocol, broker)] };
        Change(mock => mock with { EverySeconds = seconds, Protocols = [protocol] });
    }

    [Given("^« (.+) » est aussi sur (\\S+)$")]
    public void AlsoOver(string operation, string protocol) => mocks[operation] = mocks[operation] with { Protocols = [.. mocks[operation].Protocols, protocol] };

    [Given("^Microcks envoie les exemples de « (.+) » sur « (.+) »$")]
    public void SendsOn(string operation, string channels)
    {
        var addresses = channels.Split(", ");
        mocks[operation] = mocks[operation] with { Examples = [.. mocks[operation].Examples.Zip(addresses, (example, channel) => example with { Channel = channel })] };
    }

    [Given("^Microcks ne donne pas l'adresse de son broker$")]
    public void NoBroker() => component = component with { Brokers = [new EventMockBroker("MQTT", "mqtt.acme.test")] };

    [Given("^Microcks n'a pas de composant asynchrone$")]
    public void NoComponent() => component = component with { Enabled = false };

    [Given("^l'envoi de « (.+) » est arrêté$")]
    public void SendingStopped(string operation) => mocks[operation] = mocks[operation] with { EverySeconds = 0 };

    [Given("^« (.+) » demande un envoi toutes les (\\d+) secondes$")]
    public void AskedEvery(string operation, int seconds) => mocks[operation] = mocks[operation] with { EverySeconds = seconds };

    [Given("^« (.+) » répond à une demande$")]
    public void OnRequest(string operation) => mocks[operation] = mocks[operation] with { OnRequest = true };

    [Given("^« (.+) » n'a pas de protocole que Foundry connaît$")]
    public void UnknownProtocol(string operation) => mocks[operation] = mocks[operation] with { Protocols = ["PULSAR"] };

    [Given("^les exemples de « (.+) » attendent un autre appel$")]
    public void AwaitACall(string operation) =>
        mocks[operation] = mocks[operation] with { Examples = [.. mocks[operation].Examples.Select(example => example with { Channel = null })] };

    [Given("^Inès a relu « (.+) » de « (.+) » dans Foundry$")]
    public void Reviewed(string example, string operation) => reviewed.Add(new DeliveredApiExample(
        new ExampleOfOperation(new OperationKey(operation), example),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", null), new ValueList<string>([])), new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", clock.Now), clock.Now), null))));

    [Given("^Foundry ne connaît pas l'adresse de Microcks pour le navigateur$")]
    public void NoConsole() => console = null;

    [Given("^une passe faite avant que Foundry garde les exemples d'un canal$")]
    public void APassBefore() => beforeTheMocks = true;

    [Given("^une passe a gardé les exemples, puis Microcks s'est arrêté$")]
    public async Task ThenStopped()
    {
        await PassAsync();
        stopped = true;
    }

    [Given("^orders-events est privée à payments-team$")]
    public Task Private() => ShownAsync(ApiVisibility.Private);

    [Given("^orders-events est publique, et ouverte à Lumen Bank$")]
    public async Task OpenToTheOutside()
    {
        await ShownAsync(ApiVisibility.Public);
        await new DecidePartnerOpeningUseCase(this, companies, new FilePartnerDecisionJournal(directory), clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Orders.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [When("^Karim ouvre le canal « (.+) »$")]
    public Task KarimOpens(string operation) => OpenAsync(operation, Karim);

    [When("^Léa, de Lumen Bank, ouvre le canal « (.+) »$")]
    public Task LeaOpens(string operation) => OpenAsync(operation, PartnerUser.Of(LumenBank.Id.Value));

    [Then("^il lit les exemples :$")]
    public void HeReads(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["exemple"], row["en-têtes"], row["contenu"], row["origine"], row["relu"])),
        Mock.Examples.Select(example => (example.Name, string.Join(", ", example.Headers.Select(header => header.Name + ": " + header.Value)), example.Content,
            example.OfContract ? "contrat" : "un autre fichier", example.Reviewed ? "oui" : "non")));

    [Then("^aucun exemple n'est dit relu$")]
    public void NoneReviewed()
    {
        Assert.NotEmpty(Mock.Examples);
        Assert.DoesNotContain(Mock.Examples, example => example.Reviewed);
    }

    [Then("^les exemples sont rangés :$")]
    public void Sorted(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["exemple"], row["message"])),
        Mock.Examples.Select(example => (example.Name, example.Message is { } place ? Page.Channel!.Messages[place].Name! : "non dit")));

    [Then("^il écoute « (.+) » sur « (.+) », en (\\S+), toutes les (\\d+) secondes$")]
    public void HeListens(string destinations, string broker, string protocol, int seconds)
    {
        Assert.Equal((EventMockStanding.Sent, seconds), (Mock.Standing, Mock.EverySeconds));
        var target = Assert.Single(Mock.Targets);
        Assert.Equal((protocol, true, broker, destinations), (target.Protocol, target.Confirmed, target.Broker, string.Join(", ", target.Destinations)));
    }

    [Then("^il lit que Microcks ne dit pas s'il envoie en (\\S+), sur « (.+) » de « (.+) », et aucun intervalle$")]
    public void NotToldWhetherSent(string protocol, string destination, string broker)
    {
        Assert.Equal((EventMockStanding.Unconfirmed, null), (Mock.Standing, Mock.EverySeconds));
        var target = Assert.Single(Mock.Targets);
        Assert.Equal((protocol, false, broker, destination), (target.Protocol, target.Confirmed, target.Broker, Assert.Single(target.Destinations)));
    }

    [Then("^Microcks envoie toutes les (\\d+) secondes sur (\\S+), et ne dit pas s'il envoie sur (\\S+)$")]
    public void SentOverOneOnly(int seconds, string sent, string untold)
    {
        Assert.Equal((EventMockStanding.Sent, seconds), (Mock.Standing, Mock.EverySeconds));
        Assert.Equal([(sent, true), (untold, false)], Mock.Targets.Select(target => (target.Protocol, target.Confirmed)));
    }

    [Then("^il lit le topic « (.+) », et que l'adresse du broker n'est pas connue$")]
    public void NoBrokerTold(string topic)
    {
        var target = Assert.Single(Mock.Targets);
        Assert.Equal((null, topic), (target.Broker, Assert.Single(target.Destinations)));
    }

    [Then("^la page dit que Microcks n'envoie pas ces messages : (.+)$")]
    public void NotSent(string reason) => Assert.Equal(reason, Mock.Standing switch
    {
        EventMockStanding.NoComponent => "composant absent",
        EventMockStanding.Stopped => "envoi arrêté",
        EventMockStanding.IntervalNotServed => "intervalle non servi",
        EventMockStanding.OnRequest => "sur demande",
        EventMockStanding.NoProtocol => "protocole non dit",
        EventMockStanding.NoExample => "aucun exemple envoyé",
        _ => "envoyés",
    });

    [Then("^elle ne donne ni adresse, ni protocole, ni intervalle$")]
    public void NoAddress()
    {
        Assert.Empty(Mock.Targets);
        Assert.Null(Mock.EverySeconds);
        Assert.Equal(0, Mock.DestinationsLeftOut);
    }

    [Then("^les exemples restent lisibles$")]
    public void StillReadable() => Assert.Equal(["commande payée", "commande vide", "commande géante"], Mock.Examples.Select(example => example.Name));

    [Then("^« Ouvrir dans Microcks » mène à « (.+) »$")]
    public void OpenedInMicrocks(string address) => Assert.Equal(address, Page.MicrocksUrl);

    [Then("^depuis « (.+) », à « (.+) »$")]
    public void OpenedFrom(string example, string address) => Assert.Equal(address, Assert.Single(Mock.Examples, one => one.Name == example).MicrocksUrl);

    [Then("^la page n'a aucun lien vers Microcks$")]
    public void NoLink()
    {
        Assert.Null(Page.MicrocksUrl);
        Assert.All(Mock.Examples, example => Assert.Null(example.MicrocksUrl));
    }

    [Then("^la page dit que le contrat est illisible$")]
    public void Unreadable() => Assert.Equal(ChannelReading.Unreadable, Page.Reading);

    [Then("^la page montre le message et dit que la prochaine passe lira ses exemples$")]
    public void Awaited()
    {
        Assert.Equal((ChannelReading.Read, "OrderCreated"), (Page.Reading, Assert.Single(Page.Channel!.Messages).Name));
        Assert.Null(Page.Mock);
    }

    [Then("^il lit (\\d+) exemples, et que (\\d+) autres ne sont pas montrés$")]
    public void SomeLeftOut(int shown, int leftOut) => Assert.Equal((shown, leftOut), (Mock.Examples.Count, Mock.LeftOut));

    [Then("^il lit (\\d+) topics, et que (\\d+) autres ne sont pas montrés$")]
    public void DestinationsLeftOut(int shown, int leftOut)
    {
        var destinations = Assert.Single(Mock.Targets).Destinations;
        Assert.Equal((shown, "ordersevents-1.0.0-orders-1", "ordersevents-1.0.0-orders-" + shown), (destinations.Count, destinations[0], destinations[^1]));
        Assert.Equal(leftOut, Mock.DestinationsLeftOut);
    }

    [Then("^elle est refusée$")]
    public void Refused() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Then("^il lit que l'API est inconnue$")]
    public void Unknown() => Assert.IsType<ApiNotInCatalogueException>(refusal);

    [Then("^ni la page de Léa ni la page publique ne disent un exemple, un topic ou un broker$")]
    public async Task NothingOutside()
    {
        var (journal, before) = (new FilePartnerDecisionJournal(directory), Files());
        var (partners, open) = (new FilePartnerCatalogueStore(directory), new FilePublicCatalogueStore(directory));
        await new ProjectPartnerCataloguesUseCase(this, PartnerContentOf.Of(operations), journal, companies, partners).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        await new ProjectPublicCatalogueUseCase(this, PublicContentOf.Of(operations), visibilities, journal, open).HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Stop);

        var views = string.Join('\n', Files().Except(before).Select(File.ReadAllText));
        Assert.Contains(Created, views, StringComparison.Ordinal);
        Assert.All(["commande", "ord_1", "ordersevents", "kafka.acme.test"], secret => Assert.DoesNotContain(secret, views, StringComparison.OrdinalIgnoreCase));
    }

    Task<InternalCatalogue?> IKeptCatalogueGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(InternalCatalogue.Of(
        CatalogueEntries.MostRecentOf([new CatalogueEntry(new ServedApi(Orders, ApiProtocol.Events), new ApiImport(ApiOwner.Of([Team]), new ImportDate(clock.Now))).ExaminedAs(ApiExamples.Of(reviewed))]),
        new CataloguePass(new CatalogueTimeline(clock.Now, VersionsInForce.Of([Orders], [])), ProposedVersions.Of(VersionComparisons.None))));

    Task<PrivateApis> IKeptCatalogueGateway.PrivateApisAsync(CancellationToken cancellationToken) => visibilities.PrivateApisAsync(cancellationToken);

    ValueTask<IReadOnlyList<string>> IDesignEventOperations.OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<string>>([.. mocks.Keys]);

    ValueTask<ContractDocument?> IMicrocksEventContractsGateway.EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(new ContractDocument("asyncapi.yaml", contract));

    ValueTask<EventMocks?> IMicrocksEventMocksGateway.MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        stopped ? ValueTask.FromException<EventMocks?>(new MicrocksUnavailableException()) : ValueTask.FromResult<EventMocks?>(new EventMocks(component, [.. mocks.Values]));

    private void Hold(string operation, IEnumerable<EventMockExample> examples)
    {
        var like = mocks.GetValueOrDefault(Created) ?? new EventOperationMock(operation, 0, [], []);
        mocks[operation] = like with { Operation = operation, Examples = [.. examples] };
    }

    private void Change(Func<EventOperationMock, EventOperationMock> change)
    {
        foreach (var operation in mocks.Keys.ToList())
        {
            mocks[operation] = change(mocks[operation]);
        }
    }

    private Task ShownAsync(ApiVisibility visibility) => visibilities.RecordAsync(Orders.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Claire", Team), clock.Now)), Stop);

    /// <summary>What the pass does for an Events API: what Microcks does not give now leaves the document kept before.</summary>
    private async Task PassAsync()
    {
        try
        {
            var described = (await texts.EventOperationsAsync(Orders, Stop))!;
            await operations.WriteAsync(
                Orders, beforeTheMocks ? described with { Channels = described.Channels! with { Mocks = null } } : described, new OperationsTraffic(clock.Now, []), [], Stop);
        }
        catch (CatalogueContractUnavailableException) when (stopped)
        {
            Assert.NotNull(await operations.ReadAsync(Orders, Stop));
        }
    }

    private async Task OpenAsync(string operation, IUserAuthorization person)
    {
        await PassAsync();
        refusal = await Record.ExceptionAsync(async () =>
            opened = await new ReadEventChannelUseCase(this, operations, operations, console, person).HandleAsync(new ReadEventChannelQuery(Orders.Name, operation), Stop));
    }

    private string[] Files() => Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
}
