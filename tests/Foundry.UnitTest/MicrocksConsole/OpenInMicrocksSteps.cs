// Bindings of open-in-microcks.feature, at the use-case level: the page of refunds.create as Karim reads it (ReadApiOperationUseCase)
// and, once the views of the partners are written, as Léa does (ReadPartnerOperationUseCase), page and Markdown.
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.PartnerOpenings;
using Reqnroll;

namespace Foundry.UnitTest.MicrocksConsole;

[Binding]
[Scope(Tag = "open-in-microcks")]
public sealed class OpenInMicrocksSteps : IDisposable
{
    private const string Refunds = "POST /payments/{paymentId}/refunds";

    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly DateTimeOffset Delivered = new(2026, 12, 19, 9, 0, 0, TimeSpan.Zero);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-console-").FullName;
    private readonly PassTime clock = new() { Now = Delivered.AddDays(1) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly CatalogueSources sources = new();
    private readonly List<DeliveredApiExample> delivered = [];
    private readonly List<ImportedExampleRequest> imported = [];
    private Uri? microcks;
    private OperationPageViewModel? karims;
    private PartnerOperationViewModel? leas;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^acme-payments 2\.3\.0, de payments-team, et ses exemples « (.+) » et « (.+) » lus dans Microcks$")]
    public void TheExamplesRead(string first, string second)
    {
        foreach (var example in new[] { first, second })
        {
            delivered.Add(Reviewed(example));
            imported.Add(new ImportedExampleRequest(Refunds, example, "POST", "/payments/1/refunds", string.Empty, new Dictionary<string, string>(), "{}"));
        }
    }

    [Given("^l'exemple « (.+) » d'acme-payments, que Microcks n'a pas encore importé$")]
    public void AnExampleNotImported(string example) => delivered.Add(Reviewed(example));

    [Given("^Foundry relié au Microcks « (.+) »$")]
    public void ConnectedTo(string address) => microcks = new Uri(address);

    [Given("^Foundry sans Microcks$")]
    public void WithoutMicrocks() => microcks = null;

    [When("^Karim ouvre la page de refunds.create$")]
    public async Task KarimOpens()
    {
        var operations = await KeptAsync();
        var read = new ReadApiOperationUseCase(sources, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), microcks, SignedInUser.MemberOf("checkout-team"));
        karims = (await read.HandleAsync(new ReadApiOperationQuery(Payments.Name, "refunds.create"), Stop)).Operation;
    }

    [When("^Léa, de Lumen Bank, ouvre la page de refunds.create$")]
    public async Task LeaOpens()
    {
        var operations = await KeptAsync();
        var journal = new FilePartnerDecisionJournal(directory);
        var views = new FilePartnerCatalogueStore(directory);
        await new DecidePartnerOpeningUseCase(sources, companies, journal, clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Payments.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
        await new ProjectPartnerCataloguesUseCase(sources, PartnerContentOf.Of(operations), journal, companies, views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        leas = await new ReadPartnerOperationUseCase(views, PartnerUser.Of(LumenBank.Id.Value)).HandleAsync(new ReadPartnerOperationQuery(Payments.Name.Value, "refunds.create"), Stop);
    }

    [Then("^« Ouvrir dans Microcks » mène à « (.+) »$")]
    public void TheLinkLeadsTo(string address) => Assert.Equal(address, karims!.MicrocksUrl);

    [Then("^l'exemple « (.+) » mène à « (.+) »$")]
    public void TheExampleLeadsTo(string example, string address) => Assert.Equal(address, AddressOf(example));

    [Then("^l'exemple « (.+) » n'a pas d'adresse à lui$")]
    public void TheExampleHasNone(string example) => Assert.Null(AddressOf(example));

    [Then("^ni l'opération ni ses exemples n'ont d'adresse dans Microcks$")]
    public void NoAddress()
    {
        Assert.Null(karims!.MicrocksUrl);
        Assert.Equal(delivered.Count, karims.Examples.Reviewed.Count);
        Assert.All(karims.Examples.Reviewed, example => Assert.Null(example.MicrocksUrl));
    }

    [Then("^ni sa page ni son Markdown ne disent « (.+) »$")]
    public void LeaReadsNothingOf(string word)
    {
        var markdown = new WritePartnerOperationContextUseCase(new MessagesOperationContextWording()).Handle(new WritePartnerOperationContextQuery(leas!, Language.French));
        Assert.Equal("refunds.create", leas!.Operation);
        Assert.DoesNotContain(word, JsonSerializer.Serialize(leas) + markdown, StringComparison.OrdinalIgnoreCase);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private string? AddressOf(string example) => Assert.Single(karims!.Examples.Reviewed, reviewed => reviewed.Example == example).MicrocksUrl;

    /// <summary>What the last pass kept: the API with its examples, its operation, and the requests of the examples Microcks holds.</summary>
    private async Task<FileApiOperationsStore> KeptAsync()
    {
        await sources.WriteAsync(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Team]), new ImportDate(null))).ExaminedAs(ApiExamples.Of(delivered))], clock.Now), Stop);
        var operations = new FileApiOperationsStore(directory);
        await operations.WriteAsync(Payments, new CatalogueOperationDescription([new CatalogueOperation(Refunds, "refunds.create", null, [])]), new OperationsTraffic(clock.Now, []), imported, Stop);
        return operations;
    }

    private static DeliveredApiExample Reviewed(string example)
    {
        string[] origins = ["dictionary"];
        return new(new ExampleOfOperation(new OperationKey(Refunds), example), new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", "201"), origins.ToValueList()), new ExampleEndorsement(new ExampleReviewer("Inès", Delivered.AddDays(-1)), Delivered)));
    }
}
