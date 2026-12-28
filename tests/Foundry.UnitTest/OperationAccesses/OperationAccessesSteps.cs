// Bindings of operation-accesses.feature, at the use-case level: the text of the contract is described by Contract governance, kept by
// the real store of files, then read by Karim (ReadApiOperationUseCase) and, once the views of the partners are written, by Léa
// (ReadPartnerOperationUseCase); an agent reads the Markdown of the same page, in French.
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.PartnerOpenings;
using Reqnroll;

namespace Foundry.UnitTest.OperationAccesses;

[Binding]
[Scope(Tag = "operation-accesses")]
public sealed class OperationAccessesSteps : IDisposable
{
    private const string Title = "## Authentification\n\n";

    private static readonly ApiIdentity Rates = ApiIdentity.Of("acme-rates", "1.2.0");
    private static readonly TeamSpaceId Team = new("rates-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly MessagesOperationContextWording Wording = new();

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-accesses-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly CatalogueSources sources = new();
    private readonly FileApiOperationsStore operations;
    private readonly FilePartnerDecisionJournal journal;
    private readonly FilePartnerCatalogueStore views;
    private readonly PublishedContractTexts texts;
    private CatalogueOperationDescription described = new([]);
    private string contract = string.Empty;
    private string? opened;

    public OperationAccessesSteps()
    {
        texts = new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance);
        operations = new FileApiOperationsStore(directory);
        journal = new FilePartnerDecisionJournal(directory);
        views = new FilePartnerCatalogueStore(directory);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^acme-rates 1\.2\.0, de rates-team, dont le contrat est :$")]
    public async Task TheContract(string text)
    {
        contract = text;
        await KeepAsync((await texts.OperationsAsync(contract, Stop))!);
        await sources.WriteAsync(InternalCatalogue.Of([
            new CatalogueEntry(new ServedApi(Rates, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Team]), new ImportDate(null))),
        ], clock.Now), Stop);
        await new DecidePartnerOpeningUseCase(sources, companies, journal, clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Rates.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [Given("^une passe faite avant que Foundry garde l'authentification$")]
    public Task APassBefore() => KeepAsync(new([.. described.Operations.Select(operation => operation with { Security = null })]));

    [Given("^le contrat nomme sa clé « (\\S+) » et la réponse de rates.partner porte « (\\S+) »$")]
    public async Task TheKeyIsNamed(string key, string field) => await KeepAsync((await texts.OperationsAsync(
        contract.Replace("X-Api-Key", key, StringComparison.Ordinal).Replace(
            "{connexion: []}], responses: {'200': {description: Les taux}}",
            "{connexion: []}], responses: {'200': {description: Les taux, content: {application/json: {schema: {type: object, properties: {" + field + ": {type: integer}, taux: {type: number}}}}}}}",
            StringComparison.Ordinal), Stop))!);

    [Given(@"^Inès, de rates-team, masque « (\S+) » de la réponse (\d+) de « (.+) »$")]
    public Task InesMasks(string field, string status, string operation) =>
        new DecidePartnerMaskUseCase(sources, operations, journal, clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Rates.Name, new MaskedField(new OperationKey(operation), new FieldSpot("response " + status, field)), PartnerMaskKind.Masking, new PartnerDecider("Inès")), Stop);

    [When(@"^Karim ouvre la page de (\S+)$")]
    public void KarimOpens(string operation) => opened = operation;

    [When(@"^Léa, de Lumen Bank, ouvre la page de (\S+)$")]
    public async Task LeaOpens(string operation)
    {
        await new ProjectPartnerCataloguesUseCase(sources, PartnerContentOf.Of(operations), journal, companies, views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        opened = operation;
    }

    [Then("^son agent lit l'authentification « (.+) »$")]
    public async Task TheAgentReadsTheAccesses(string accesses) =>
        Assert.Contains(Title + "Texte du contrat :\n\n```text\n" + accesses + "\n```\n\n## Champs", await KarimsMarkdownAsync(), StringComparison.Ordinal);

    [Then("^son agent lit « (.+) »$")]
    public async Task TheAgentReads(string sentence) =>
        Assert.Contains(Title + sentence + "\n\n## Champs", await KarimsMarkdownAsync(), StringComparison.Ordinal);

    [Then("^son agent ne lit rien de ce que le mock vérifie$")]
    public async Task NothingOfTheMock() => Assert.DoesNotContain("Le mock", await KarimsMarkdownAsync(), StringComparison.Ordinal);

    [Then("^son agent lit sous l'adresse du mock « (.+) »$")]
    public async Task UnderTheMock(string sentence)
    {
        var markdown = await KarimsMarkdownAsync();
        Assert.Contains("/acme-rates/1.2.0\n```\n\n" + sentence + "\n\n## Opération", markdown, StringComparison.Ordinal);
    }

    [Then("^sa page et son Markdown disent la même authentification que la page de Karim$")]
    public async Task LeaReadsTheSame()
    {
        var karims = (await KarimsPageAsync()).Operation!;
        var leas = await LeasPageAsync();
        Assert.Equal(karims.Security!, leas.Security!);
        Assert.Equal(karims.SecurityOptional, leas.SecurityOptional);
        Assert.Equal(Told(await KarimsMarkdownAsync()), Told(Markdown(leas)));
    }

    [Then("^ni sa page ni son Markdown ne parlent d'authentification$")]
    public async Task NothingForLea()
    {
        var page = await LeasPageAsync();
        Assert.Null(page.Security);
        Assert.False(page.SecurityOptional);
        Assert.DoesNotContain("Authentification", Markdown(page), StringComparison.Ordinal);
        Assert.DoesNotContain("Risk", Markdown(page), StringComparison.OrdinalIgnoreCase);
    }

    [Then(@"^Inès lit que (\d+) textes sont retirés$")]
    public async Task InesReadsHowMany(int withheld)
    {
        var openings = await new ReadPartnerOpeningsUseCase(sources, PartnerContentOf.Of(operations), companies, journal, SignedInUser.ManagerOf(Team.Value)).HandleAsync(new ReadPartnerOpeningsQuery(Rates.Name), Stop);
        Assert.Equal(withheld, openings.Withheld);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private Task KeepAsync(CatalogueOperationDescription read)
    {
        described = read;
        return operations.WriteAsync(Rates, read, new OperationsTraffic(clock.Now, []), [], Stop);
    }

    private Task<ApiOperationViewModel> KarimsPageAsync() =>
        new ReadApiOperationUseCase(sources, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), new Uri("https://microcks.acme.internal/"), SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadApiOperationQuery(Rates.Name, opened), Stop);

    private async Task<string> KarimsMarkdownAsync() =>
        new WriteOperationContextUseCase(Wording).Handle(new WriteOperationContextQuery(await KarimsPageAsync(), Language.French));

    private Task<PartnerOperationViewModel> LeasPageAsync() =>
        new ReadPartnerOperationUseCase(views, PartnerUser.Of(LumenBank.Id.Value)).HandleAsync(new ReadPartnerOperationQuery(Rates.Name.Value, opened!), Stop);

    private static string Markdown(PartnerOperationViewModel page) => new WritePartnerOperationContextUseCase(Wording).Handle(new WritePartnerOperationContextQuery(page, Language.French));

    /// <summary>What the Markdown says of the authentication, up to the next title.</summary>
    private static string Told(string markdown) => markdown.Split(Title)[1].Split("\n## ")[0];
}
