// Bindings of explained-fields.feature, at the use-case level: the text of the contract is described by Contract governance, kept by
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

namespace Foundry.UnitTest.ExplainedFields;

[Binding]
[Scope(Tag = "explained-fields")]
public sealed class ExplainedFieldsSteps : IDisposable
{
    private const string Unknown = "Descriptions, valeurs par défaut et exemples du contrat : pas encore connus, la prochaine passe du catalogue les lit.";

    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly OperationKey Create = new("POST /refunds");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly MessagesOperationContextWording Wording = new();

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-explained-").FullName;
    private readonly PassTime clock = new() { Now = new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero) };
    private readonly PartnersOf companies = new(LumenBank);
    private readonly CatalogueSources sources = new();
    private readonly FileApiOperationsStore operations;
    private readonly FilePartnerDecisionJournal journal;
    private readonly FilePartnerCatalogueStore views;
    private readonly PublishedContractTexts texts;
    private CatalogueOperationDescription described = new([]);
    private OperationPageViewModel page = null!;
    private PartnerOperationViewModel leas = null!;
    private string markdown = string.Empty;

    public ExplainedFieldsSteps()
    {
        texts = new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance);
        operations = new FileApiOperationsStore(directory);
        journal = new FilePartnerDecisionJournal(directory);
        views = new FilePartnerCatalogueStore(directory);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^acme-payments 2\.3\.0, de payments-team, dont le contrat est :$")]
    public async Task TheContract(string text)
    {
        await KeepAsync((await texts.OperationsAsync(text, Stop))!);
        await sources.WriteAsync(InternalCatalogue.Of([
            new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Team]), new ImportDate(null))),
        ], clock.Now), Stop);
        await new DecidePartnerOpeningUseCase(sources, companies, journal, clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Payments.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [Given("^une passe faite avant que Foundry garde ces textes$")]
    public Task APassBefore() => KeepAsync(described with
    {
        Operations = [.. described.Operations.Select(operation => operation with { MeaningsRead = false, Fields = [.. operation.Fields.Select(field => field with { Meaning = null })] })],
    });

    [Given(@"^Inès, de payments-team, masque « (\S+) » de la requête$")]
    public Task InesMasks(string field) =>
        new DecidePartnerMaskUseCase(sources, operations, journal, clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Payments.Name, new MaskedField(Create, new FieldSpot("body", field)), PartnerMaskKind.Masking, new PartnerDecider("Inès")), Stop);

    [When(@"^Karim ouvre la page de (\S+)$")]
    public async Task KarimOpens(string operation)
    {
        var read = await new ReadApiOperationUseCase(sources, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), null, SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadApiOperationQuery(Payments.Name, operation), Stop);
        page = read.Operation!;
        markdown = new WriteOperationContextUseCase(Wording).Handle(new WriteOperationContextQuery(read, Language.French));
    }

    [When(@"^Léa, de Lumen Bank, ouvre la page de (\S+)$")]
    public async Task LeaOpens(string operation)
    {
        await KarimOpens(operation);
        await new ProjectPartnerCataloguesUseCase(sources, PartnerContentOf.Of(operations), journal, companies, views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        leas = await new ReadPartnerOperationUseCase(views, PartnerUser.Of(LumenBank.Id.Value)).HandleAsync(new ReadPartnerOperationQuery(Payments.Name.Value, operation), Stop);
    }

    [Then("^il lit pour « (.+) » la description « (.*) », le défaut « (.*) » et l'exemple « (.*) »$")]
    public void HeReads(string field, string description, string preset, string example)
    {
        var meaning = Of(page.Fields, field).Meaning!;
        Assert.Equal((Said(description), Said(preset), Said(example)), (meaning.Description, meaning.Default, meaning.Example));
        Assert.False(page.AwaitsMeanings);
    }

    [Then("^seul « (.+) » est abandonné dans la requête$")]
    public void OnlyOneIsDeprecated(string field) => Assert.Equal(field, Assert.Single(page.Fields, one => one.Meaning is { Deprecated: true }).Name);

    [Then("^il ne lit rien de plus pour « (.+) »$")]
    public void NothingMore(string field) => Assert.Null(Of(page.Fields, field).Meaning);

    [Then("^son agent lit exactement pour « (.+) » :$")]
    public void TheAgentReads(string field, string block) =>
        Assert.Equal(block.ReplaceLineEndings("\n"), Assert.Single(Blocks(), one => one.StartsWith("Champ : " + field + "\n", StringComparison.Ordinal)));

    [Then(@"^son agent lit exactement la réponse (\d+) :$")]
    public void TheAgentReadsTheAnswer(string status, string block) =>
        Assert.Equal(block.ReplaceLineEndings("\n"), Assert.Single(Blocks(), one => one.StartsWith("Réponse · " + status, StringComparison.Ordinal)));

    [Then("^elle lit « (.+) » sans rien de plus, et « (.+) » comme Karim$")]
    public void LeaReads(string silent, string same)
    {
        Assert.Null(Of(leas.Fields, silent).Meaning);
        Assert.Equal(Of(page.Fields, same).Meaning, Of(leas.Fields, same).Meaning);
        Assert.Contains("Exemple du contrat : USD", LeasMarkdown(), StringComparison.Ordinal);
    }

    [Then("^elle lit « (.+) », et de « (.+) » la seule description « (.+) »$")]
    public void LeaReadsTheDescriptionAlone(string visible, string field, string description)
    {
        Assert.Single(leas.Fields, one => one.Name == visible);
        Assert.Equal(new CatalogueFieldMeaning { Description = description }, Of(leas.Fields, field).Meaning);
    }

    [Then("^(.+) n'apparaît ni sur sa page ni dans son Markdown$")]
    public void NothingOf(string masked)
    {
        Assert.DoesNotContain(leas.Fields, field => field.Name == masked);
        Assert.DoesNotContain(masked, LeasMarkdown(), StringComparison.OrdinalIgnoreCase);
    }

    [Then(@"^Inès lit que (\d+) textes sont retirés$")]
    public async Task InesReadsHowMany(int withheld) => Assert.Equal(withheld, (await new ReadPartnerOpeningsUseCase(
        sources, PartnerContentOf.Of(operations), companies, journal, SignedInUser.ManagerOf(Team.Value)).HandleAsync(new ReadPartnerOpeningsQuery(Payments.Name), Stop)).Withheld);

    [Then("^la page et son agent disent qu'ils ne sont pas encore connus$")]
    public void NotKnownYet()
    {
        Assert.True(page.AwaitsMeanings);
        Assert.Contains("## Champs\n\n" + Unknown + "\n\n", markdown, StringComparison.Ordinal);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static string? Said(string text) => text.Length == 0 ? null : text;

    private static CatalogueField Of(IReadOnlyList<CatalogueField> fields, string name) => Assert.Single(fields, field => field.Name == name);

    /// <summary>The blocks of the texts of the contract in the Markdown of Karim.</summary>
    private IEnumerable<string> Blocks() => markdown.Split("```text\n").Skip(1).Select(block => block.Split("\n```")[0]);

    private string LeasMarkdown() => new WritePartnerOperationContextUseCase(Wording).Handle(new WritePartnerOperationContextQuery(leas, Language.French));

    private Task KeepAsync(CatalogueOperationDescription read)
    {
        described = read;
        return operations.WriteAsync(Payments, read, new OperationsTraffic(clock.Now, []), [], Stop);
    }
}
