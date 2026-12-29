// Bindings of operation-answers.feature, at the use-case level: the text of the contract is described by Contract governance, kept by
// the real store of files beside the catalogue of the pass, then read by Karim (ReadApiOperationUseCase) and, once the views of the
// partners are written, by Léa (ReadPartnerOperationUseCase); an agent reads the Markdown of the same page. The words are the
// product's French labels (MessageBundle).
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Messages;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.PartnerOpenings;
using Reqnroll;

namespace Foundry.UnitTest.OperationAnswers;

[Binding]
[Scope(Tag = "operation-answers")]
public sealed class OperationAnswersSteps : IDisposable
{
    private const string Separator = " · ";

    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly MessagesOperationContextWording Wording = new();
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-answers-").FullName;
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

    public OperationAnswersSteps()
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
        contract = text;
        await KeepAsync((await texts.OperationsAsync(contract, Stop))!);
        await sources.WriteAsync(InternalCatalogue.Of([
            new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Team]), new ImportDate(null))),
        ], clock.Now), Stop);
        await new DecidePartnerOpeningUseCase(sources, companies, journal, clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), new PartnerMove(new PartnerOpening(Payments.Name, LumenBank.Id), PartnerDecisionKind.Opening), new PartnerDecider("Inès")), Stop);
    }

    [Given("^le contrat de refunds.list répond (une liste|une liste sous « data »)$")]
    public async Task TheListAnswers(string shape)
    {
        const string List = "{type: array, items: {$ref: '#/components/schemas/Refund'}}";
        Assert.Contains(List, contract, StringComparison.Ordinal);
        var answered = shape == "une liste" ? contract : contract.Replace(List, "{type: object, properties: {data: " + List + "}}", StringComparison.Ordinal);
        await KeepAsync((await texts.OperationsAsync(answered, Stop))!);
    }

    [Given("^une passe faite avant que Foundry garde le contenu des réponses$")]
    public Task APassBefore() => KeepAsync(described with { Answers = [.. described.Answers.Select(answer => answer with { Body = null })] });

    [Given(@"^Inès, de payments-team, masque « (\S+) » de la réponse (\d+) de « (.+) »$")]
    public Task InesMasks(string field, string status, string operation) =>
        new DecidePartnerMaskUseCase(sources, operations, journal, clock, SignedInUser.ManagerOf(Team.Value)).HandleAsync(
            new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Payments.Name, new MaskedField(new OperationKey(operation), new FieldSpot("response " + status, field)), PartnerMaskKind.Masking, new PartnerDecider("Inès")), Stop);

    [When(@"^Karim ouvre la page de (\S+)$")]
    public void KarimOpens(string operation) => opened = operation;

    [When(@"^Léa, de Lumen Bank, ouvre la page de (\S+)$")]
    public async Task LeaOpens(string operation)
    {
        await new ProjectPartnerCataloguesUseCase(sources, PartnerContentOf.Of(operations), journal, companies, views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Stop);
        opened = operation;
    }

    [Then("^les réponses de la page sont :$")]
    public async Task TheAnswers(Table expected) => Assert.Equal(
        expected.Rows.Select(row => string.Join(" | ", row["statut"], row["description"], row["contenu"], row["champs"])),
        Answers((await KarimsPageAsync()).Operation!.Answers).Select(Told));

    [Then("^le Markdown que lit son agent dit les mêmes réponses que la page, dans des blocs de texte du contrat$")]
    public async Task TheAgentReadsTheSame()
    {
        var page = await KarimsPageAsync();
        AssertSays(Answers(page.Operation!.Answers), Markdown(page));
    }

    [Then(@"^la réponse (\S+) de la page de Léa montre « (.+) »$")]
    public async Task LeaReads(string status, string fields) =>
        Assert.Equal(fields, string.Join(", ", Assert.Single(Answers((await LeasPageAsync()).Answers), answer => answer.Status == status).Fields.Select(field => field.Name)));

    [Then(@"^(\S+) n'apparaît ni sur la page de Léa ni dans son Markdown$")]
    public async Task LeaNeverReads(string name)
    {
        var page = await LeasPageAsync();
        Assert.DoesNotContain(name, string.Join('\n', Answers(page.Answers).Select(Told)) + Markdown(page), StringComparison.OrdinalIgnoreCase);
        Assert.All(Answers(page.Answers), answer => Assert.NotEmpty(answer.Fields));
    }

    [Then(@"^Inès lit que (\d+) textes sont retirés$")]
    public async Task InesReadsHowMany(int withheld)
    {
        var openings = await new ReadPartnerOpeningsUseCase(sources, PartnerContentOf.Of(operations), companies, journal, SignedInUser.ManagerOf(Team.Value)).HandleAsync(new ReadPartnerOpeningsQuery(Payments.Name), Stop);
        Assert.Equal(withheld, openings.Withheld);
    }

    [Then("^la page de Léa et son Markdown disent les mêmes réponses que la page de Karim$")]
    public async Task LeaReadsTheSame()
    {
        var page = await LeasPageAsync();
        Assert.Equal(Answers((await KarimsPageAsync()).Operation!.Answers).Select(Told), Answers(page.Answers).Select(Told));
        AssertSays(Answers(page.Answers), Markdown(page));
    }

    [Then("^la page ne connaît pas encore les réponses, et le Markdown que lit son agent dit « (.+) »$")]
    public async Task NotKnownYet(string told)
    {
        var page = await KarimsPageAsync();
        Assert.Null(page.Operation!.Answers);
        Assert.Equal(["201", "422"], page.Operation.Responses);
        Assert.Contains("## Réponses\n\n" + told + "\n", Markdown(page), StringComparison.Ordinal);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private Task KeepAsync(CatalogueOperationDescription read)
    {
        described = read;
        return operations.WriteAsync(Payments, read, new OperationsTraffic(clock.Now, []), [], Stop);
    }

    private Task<ApiOperationViewModel> KarimsPageAsync() =>
        new ReadApiOperationUseCase(sources, operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), null, SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadApiOperationQuery(Payments.Name, opened), Stop);

    private Task<PartnerOperationViewModel> LeasPageAsync() =>
        new ReadPartnerOperationUseCase(views, PartnerUser.Of(LumenBank.Id.Value)).HandleAsync(new ReadPartnerOperationQuery(Payments.Name.Value, opened!), Stop);

    private static string Markdown(ApiOperationViewModel page) => new WriteOperationContextUseCase(Wording).Handle(new WriteOperationContextQuery(page, Language.French));

    private static string Markdown(PartnerOperationViewModel page) => new WritePartnerOperationContextUseCase(Wording).Handle(new WritePartnerOperationContextQuery(page, Language.French));

    private static IReadOnlyList<OperationAnswerViewModel> Answers(IReadOnlyList<OperationAnswerViewModel>? answers) => answers ?? throw new InvalidOperationException("The page knows no response.");

    /// <summary>The Markdown holds one block for each response, in their order, that says what the page says of it.</summary>
    private static void AssertSays(IReadOnlyList<OperationAnswerViewModel> answers, string markdown) => Assert.Contains(
        "## Réponses\n\n" + string.Join("\n\n", answers.Select(answer => "Texte du contrat :\n\n```text\n" + string.Join('\n', Lines(answer)) + "\n```")) + "\n\n## Exemples",
        markdown, StringComparison.Ordinal);

    private static IEnumerable<string> Lines(OperationAnswerViewModel answer) =>
        new[] { "Réponse · " + answer.Status, answer.Description, Content(answer) }.OfType<string>().Concat(answer.Fields.Select(Line));

    private static string Told(OperationAnswerViewModel answer) =>
        string.Join(" | ", answer.Status, answer.Description, Content(answer), string.Join(", ", answer.Fields.Select(Line)));

    private static string Content(OperationAnswerViewModel answer) => answer switch
    {
        { Readable: false } => French.Text("ui.operations.answers.unread"),
        { Type: null } => French.Text("ui.operations.answers.empty"),
        { Type: { Kind: "array", Items: { } items } } => French.Text("ui.operations.answers.list", French.Text("ui.operations.type." + items)),
        _ => French.Text("ui.operations.type." + answer.Type.Kind),
    };

    private static string Line(CatalogueField field)
    {
        var type = French.Text("ui.operations.type." + field.Type.Kind);
        var rules = field.Rules;
        return string.Join(Separator, new[]
        {
            field.Name, field.Type.Format is { } format ? type + ", " + format : type, field.Required ? "requis" : "facultatif",
            rules.Pattern is { } pattern ? "au motif " + pattern : null, rules.Values.Count > 0 ? "parmi " + string.Join(", ", rules.Values) : null, rules.Minimum is { } minimum ? $"de {minimum.Value} à {rules.Maximum!.Value}" : null,
        }.OfType<string>());
    }
}
