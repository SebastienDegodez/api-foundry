using System.Diagnostics.CodeAnalysis;
using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.PartnerChanges;
using Reqnroll;

// Bindings of partner-contract-texts.feature: what each company reads of the texts of a contract that name the company, a
// service or another partner, at the use-case level (FR-607, NFR-07). The stores and the journals are the real file adapters, in a
// temporary directory; what a partner reads is read back from the view the pass wrote, by the use cases of the portal.
namespace Foundry.UnitTest.PartnerContent;

[Binding]
[Scope(Tag = "partner-contract-texts")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerContractTextsSteps : IDisposable
{
    private const string Team = "payments-team";
    private static readonly DateTimeOffset Pass = new(2027, 1, 6, 9, 0, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly PartnerCompany Lumen = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly PartnerCompany Norda = new(new PartnerCompanyId("norda-bank"), "Norda Bank");
    private static readonly PartnerDecisionTrace Trace = new(new PartnerDecider("Inès"), Pass);
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-contract-texts-").FullName;
    private readonly TeamsKnown teams = new(Team, "refunds");
    private readonly Dictionary<string, string> written = [];
    private readonly FileCatalogueStore catalogue;
    private readonly FileApiOperationsStore operations;
    private readonly FilePartnerDecisionJournal journal;
    private readonly FileMigrationGuideJournal guides;
    private readonly FilePartnerCatalogueStore views;
    private VersionComparisons comparisons = VersionComparisons.None;
    private string answered = "id";

    public PartnerContractTextsSteps()
    {
        catalogue = new FileCatalogueStore(folder);
        operations = new FileApiOperationsStore(folder);
        journal = new FilePartnerDecisionJournal(folder);
        guides = new FileMigrationGuideJournal(folder);
        views = new FilePartnerCatalogueStore(folder);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Given(@"^acme-payments v2\.3\.0, de payments-team, au contrat dans « acme/payments-contracts », est ouverte à Lumen Bank et à Norda Bank$")]
    public async Task ThePaymentsAreOpen()
    {
        foreach (var company in new[] { Lumen, Norda })
        {
            await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(new PartnerMove(new PartnerOpening(Payments.Name, company.Id), PartnerDecisionKind.Opening), Trace), Token);
        }
    }

    [Given(@"^acme-billing, de billing-team, n'est ouverte à personne, et checkout-service appelle acme-payments$")]
    public void OthersAreKnown()
    {
        // Written by each pass, with the contract.
    }

    [Given(@"^le contrat écrit « (.+) » dans (.+)$")]
    public void TheContractWrites(string text, string place) => written[place] = text;

    [Given(@"^le guide publié d'un changement qui retire « (\S+) » des valeurs du champ reason$")]
    public async Task AGuideOfAValueRemoved(string value)
    {
        var name = new OperationName(Refunds, new OperationId("refunds.create"));
        var change = PaymentsProposal.Change("request", "body.reason", "enum-value", value, "removed", "breaking");
        var proposal = PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)), "3.0.0", Pass, [new ChangedOperation(name, new OperationChanges([change]))]);
        comparisons = VersionComparisons.Of([proposal]);
        await guides.RecordAsync(Payments.Name, new MigrationGuideReview(MigrationGuideId.Of(proposal, new NamedChange(name, change)),
            new GuideVerdict(new GuideReviewer(new TeamSpaceId(Team), Pass), new PublishedGuide(new GuideExplanation("Envoyez une autre valeur."), null))), Token);
    }

    [Given(@"^la réponse de refunds\.create porte le champ (\S+)$")]
    public void TheResponseCarries(string field) => answered = field;

    [Given(@"^les noms des équipes ne se lisent plus$")]
    public void TheNamesAreNotRead() => teams.Unreadable = true;

    [When(@"^les noms des équipes se lisent de nouveau$")]
    public void TheNamesAreReadAgain() => teams.Unreadable = false;

    [When(@"^une passe écrit les vues des partenaires$")]
    public async Task APassWritesTheViews()
    {
        await catalogue.WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
        [
            Entry(Payments, Team, new RepositoryName(Forge.GitHub, "acme/payments-contracts")).ExaminedAs(ApiExamples.Of([Example(Written("le nom d'un exemple vérifié") ?? "remboursement")])),
            Entry(ApiIdentity.Of("acme-billing", "1.0.0"), "billing-team", null),
        ], []), new CataloguePass(Pass, comparisons)), Token);
        await operations.WriteAsync(Payments, Contract(),
            new OperationsTraffic(Pass, [new OperationTraffic(Refunds.Value, 3, []) { Consumers = [new ConsumerTraffic("checkout-service", 3)] }]), [], Token);
        await new ProjectPartnerCataloguesUseCase(Kept, Sources, journal, new PartnersOf(Lumen, Norda), views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);
    }

    [Then(@"^Lumen Bank ne lit « (.+) » ni en page, ni en Markdown, ni dans l'index, ni par la recherche$")]
    public async Task LumenReadsItNowhere(string text)
    {
        var lea = PartnerUser.Of(Lumen.Id.Value);
        var wording = new MessagesOperationContextWording();
        var page = await PageAsync(Lumen);
        var api = await new ReadPartnerApiUseCase(views, lea).HandleAsync(new ReadPartnerApiQuery(Payments.Name.Value), Token);
        var markdown = new WritePartnerOperationContextUseCase(wording).Handle(new WritePartnerOperationContextQuery(page, Language.French));
        var index = await new WritePartnerIndexUseCase(views, new PartnersOf(Lumen, Norda), lea, wording).HandleAsync(new WritePartnerIndexQuery(Language.French), Token);
        var document = await File.ReadAllTextAsync(Path.Combine(folder, ".catalogue", "partners", "lumen-bank.json"), Token);
        using var stored = JsonDocument.Parse(document);
        var name = text.Split(' ')[^1].TrimEnd('.');
        Assert.Contains(name, JsonSerializer.Serialize(Contract(), Plain) + JsonSerializer.Serialize(Contract().Answers, Plain) + Written("le nom d'un exemple vérifié"), StringComparison.Ordinal);
        Assert.All([JsonSerializer.Serialize(page, Plain), JsonSerializer.Serialize(api, Plain), markdown, index, JsonSerializer.Serialize(stored.RootElement, Plain)],
            read => Assert.DoesNotContain(name, read, StringComparison.Ordinal));
        Assert.Equal((0, true), (await FoundAsync(views, name), await FoundAsync(await ShowingAsync(name), name) > 0));
    }

    [Then(@"^Lumen Bank lit toujours refunds\.create, son champ reason et sa réponse 201$")]
    public async Task LumenStillReadsTheOperation()
    {
        var page = await PageAsync(Lumen);
        Assert.Equal(("refunds.create", "POST /refunds"), (page.Operation, page.Key));
        Assert.Equal(["reason"], page.Fields.Select(field => field.Name));
        var answer = Assert.Single(page.Answers!);
        Assert.Equal("201", answer.Status);
        Assert.Equal(["id"], answer.Fields.Select(field => field.Name));
    }

    [Then(@"^la description de refunds\.create est (montrée|retenue) pour Lumen Bank et (montrée|retenue) pour Norda Bank$")]
    public async Task EachReadsItsOwn(string lumen, string norda)
    {
        var text = Written("la description de l'opération");
        Assert.Equal((lumen == "montrée" ? text : null, norda == "montrée" ? text : null), ((await PageAsync(Lumen)).Description, (await PageAsync(Norda)).Description));
    }

    [Then(@"^Inès, de payments-team, lit que (\d+) textes du contrat sont retenus$")]
    public async Task InesReadsHowManyTexts(int withheld) => Assert.Equal(withheld, (await TabAsync(SignedInUser.ManagerOf(Team))).Withheld);

    [Then(@"^Karim, de checkout-team, ne lit aucun texte retenu$")]
    public async Task KarimReadsNone() => Assert.Equal(0, (await TabAsync(SignedInUser.MemberOf("checkout-team"))).Withheld);

    [Then(@"^Lumen Bank lit l'avis de ce changement, et qu'il retire (\S+|une valeur qui n'est pas dite) des valeurs du champ reason$")]
    public async Task LumenReadsTheChange(string value)
    {
        var lea = PartnerUser.Of(Lumen.Id.Value);
        var changes = await new ReadPartnerChangesUseCase(views, lea).HandleAsync(new ReadPartnerChangesQuery(Payments.Name.Value), Token);
        var home = await new ReadPartnerCatalogueUseCase(views, new PartnersOf(Lumen, Norda), lea).HandleAsync(new ReadPartnerCatalogueQuery(), Token);
        var change = Assert.Single(Assert.Single(changes.Versions).Changes).Change;
        Assert.Single(home.Notices);
        Assert.Equal((value == "une valeur qui n'est pas dite" ? string.Empty : value, "enum-value", "removed"), (change.Value, change.Kind, change.Sign));
        Assert.Equal(["body", "reason"], change.Location);
    }

    [Then(@"^Inès, de payments-team, lit que (\d+) changement publié est retenu$")]
    public async Task InesReadsHowManyChanges(int withheld) => Assert.Equal(withheld, (await TabAsync(SignedInUser.ManagerOf(Team))).GuidesWithheld);

    /// <summary>How many results the search of Lumen Bank gives in these views.</summary>
    private static async Task<int> FoundAsync(FilePartnerCatalogueStore read, string name) =>
        (await new SearchPartnerCatalogueUseCase(read, PartnerUser.Of(Lumen.Id.Value)).HandleAsync(new SearchPartnerCatalogueQuery(name), Token)).Total;

    /// <summary>The view of Lumen Bank, were this name shown where the search reads it: without it, a search that finds nothing proves nothing.</summary>
    private async Task<FilePartnerCatalogueStore> ShowingAsync(string name)
    {
        var view = (await views.ReadAsync(Lumen.Id, Token))!;
        var shown = new FilePartnerCatalogueStore(Path.Combine(folder, "shown"));
        await shown.WriteAsync(view with
        {
            Contents = [.. view.Contents.Select(content => content with { Contract = content.Contract with { Operations = [.. content.Contract.Operations.Select(operation => operation with { Group = name })] } })],
        }, Token);
        return shown;
    }

    private VisibleKeptCatalogue Kept => new(catalogue, new FileVisibilityJournal(folder));

    private IPartnerContentSources Sources => PartnerContentOf.Of(operations, guides, teams: teams);

    private Task<PartnerOpeningsViewModel> TabAsync(IUserAuthorization person) =>
        new ReadPartnerOpeningsUseCase(Kept, Sources, new PartnersOf(Lumen, Norda), journal, person).HandleAsync(new ReadPartnerOpeningsQuery(Payments.Name), Token);

    private Task<PartnerOperationViewModel> PageAsync(PartnerCompany company) =>
        new ReadPartnerOperationUseCase(views, PartnerUser.Of(company.Id.Value)).HandleAsync(new ReadPartnerOperationQuery(Payments.Name.Value, "refunds.create"), Token);

    private string? Written(string place) => written.GetValueOrDefault(place);

    /// <summary>The contract of the scenario: each text at its place, nothing elsewhere.</summary>
    private CatalogueOperationDescription Contract() => new(
    [
        new CatalogueOperation(Refunds.Value, "refunds.create", Written("le groupe de l'opération"),
        [
            Field("reason", "body", "du champ") with
            {
                Rules = new CatalogueFieldRules(Written("une valeur du champ") is { } value ? ["CUSTOMER", value] : [], null, null, null, null, Written("le motif du champ"), null, null),
            },
        ])
        {
            Description = Written("la description de l'opération"),
            Security = Written("l'accès de l'opération") is { } access ? ["http bearer", access] : null,
        },
    ])
    {
        Description = Written("la description de l'API"),
        License = Written("la licence") is { } license ? new CatalogueLicense(license, null) : null,
        Answers =
        [
            new CatalogueAnswer(Refunds.Value, "201", [answered])
            {
                Body = new CatalogueAnswerBody(true, null, [Field(answered, "response 201", "d'un champ de la réponse")]) { Description = Written("la description de la réponse") },
            },
        ],
    };

    private CatalogueField Field(string name, string place, string named) =>
        new(name, place, new CatalogueFieldType("string", null, Written("le format " + named), Written("l'unité " + named)), false, new CatalogueFieldRules([], null, null, null, null, null, null, null))
        {
            Meaning = new CatalogueFieldMeaning
            {
                Description = Written("la description " + named),
                Default = Written("la valeur par défaut " + named),
                Example = Written("l'exemple " + named),
            },
        };

    private static DeliveredApiExample Example(string name) => new(
        new ExampleOfOperation(Refunds, name),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), new ValueList<string>(["contract"])),
            new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", Pass.AddDays(-1)), Pass.AddDays(-1)), new ExampleReplay(ReplayOutcome.Passed, Pass.AddHours(-1)))));

    private static CatalogueEntry Entry(ApiIdentity api, string team, RepositoryName? repository) =>
        new(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportOrigin(new ImportDate(null), repository)));

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
