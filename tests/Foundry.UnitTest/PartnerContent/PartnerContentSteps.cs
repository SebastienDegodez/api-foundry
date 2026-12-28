using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.TeamContext;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.PartnerChanges;
using Reqnroll;

// Bindings of partner-content.feature: the open part of an API at the « Portail partenaires », in a page, in Markdown and
// in the index for an agent, at the use-case level (EP-006-S02, FR-607, FR-104, FR-201, FR-202, NFR-02, NFR-07). The internal
// view a pass kept, the operations kept beside it with the traffic counted of them, the journal of the visibility, the
// journal of the openings, the views of the partner companies and the dictionary of the team folder of payments-team are
// the real file adapters, in a temporary directory; the
// rights of each person are read by the real adapter of their identity (ClaimsUserAuthorization): Inès and Karim from the
// internal issuer, Léa from the federated issuer of Lumen Bank seeded as test data. The page is the view model the entry
// point answers, read in French with the labels of the page (MessageBundle) and the words of a field shared by the page and
// the Markdown (OperationContextWords); the Markdown and the index are written with the words of the message files
// (MessagesOperationContextWording). A number of French groups its digits with a narrow no-break space: the steps write a
// plain space, read as the same.
namespace Foundry.UnitTest.PartnerContent;

[Binding]
[Scope(Tag = "partner-content")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PartnerContentSteps : IDisposable
{
    private const string Day = "yyyy-MM-dd";
    private const string LumenIssuer = "https://sso.lumen-bank.example/realms/lumen-bank";
    private const string Payments = "acme-payments";
    private const string Ledger = "acme-ledger";
    private const string Refunds = "refunds.create";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly MessagesOperationContextWording Wording = new();
    private static readonly JsonSerializerOptions AsAnswered = new(JsonSerializerDefaults.Web) { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly PartnerCompany LumenBank = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly ApiIdentity PaymentsApi = ApiIdentity.Of(Payments, "2.3.0");
    private static readonly ApiIdentity LedgerApi = ApiIdentity.Of(Ledger, "1.4.0");

    /// <summary>The techniques of the steps by their words.</summary>
    private static readonly Dictionary<string, string> Techniques = new(StringComparer.Ordinal)
    {
        ["valeurs limites"] = "boundary-values",
        ["erreur déclarée"] = "declared-error",
        ["trafic observé"] = "traffic",
    };

    private readonly string directory = Path.Combine(Path.GetTempPath(), "foundry-partner-content-" + Guid.NewGuid().ToString("N"));
    private readonly PassTime clock = new();
    private readonly FileCatalogueStore catalogue;
    private readonly FileVisibilityJournal visibilities;
    private readonly VisibleKeptCatalogue kept;
    private readonly FileApiOperationsStore operations;
    private readonly FilePartnerDecisionJournal journal;
    private readonly FilePartnerCatalogueStore views;
    private readonly List<DeliveredApiExample> examples = [];
    private readonly List<ImportedExampleRequest> requests = [];

    /// <summary>The texts of the internal view and of the team space that no partner may read, by what they are.</summary>
    private readonly List<string> internalTexts = [];
    private readonly List<string> traffic = [];
    private readonly List<string> audit = [];
    private readonly List<Exception> refusals = [];
    private PartnersOf companies = new();
    private DateTimeOffset passAt;
    private PartnerOperationViewModel? page;
    private PartnerOperationViewModel? before;
    private string? markdown;
    private string? index;

    public PartnerContentSteps()
    {
        catalogue = new FileCatalogueStore(directory);
        visibilities = new FileVisibilityJournal(directory);
        kept = new VisibleKeptCatalogue(catalogue, visibilities);
        operations = new FileApiOperationsStore(directory);
        journal = new FilePartnerDecisionJournal(directory);
        views = new FilePartnerCatalogueStore(directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Given(@"^Lumen Bank et sa connexion « Se connecter avec Lumen Bank » sont amorcées comme données de test par la plateforme$")]
    public void LumenBankIsSeeded() => companies = new PartnersOf(LumenBank);

    [Given(@"^une passe du catalogue faite le (\S+) à (\S+) garde (\S+) v(\S+) de (\S+), dont le contrat vient du dépôt (\S+), et (\S+) v(\S+) de (\S+)$")]
    public async Task APassOfTheCatalogueKeeps(
        string day, string time, string first, string firstVersion, string firstTeam, string repository, string second, string secondVersion, string secondTeam)
    {
        Assert.Equal((PaymentsApi, LedgerApi), (ApiIdentity.Of(first, firstVersion), ApiIdentity.Of(second, secondVersion)));
        passAt = At(day, time);
        internalTexts.AddRange([firstTeam, repository, secondTeam]);
        await operations.WriteAsync(LedgerApi, new CatalogueOperationDescription(
            [new CatalogueOperation("GET /entries", "ledger.entries.list", "écritures", [])]), new OperationsTraffic(passAt, []), [], Token);
        await WriteCatalogueAsync(firstTeam, repository, secondTeam);
    }

    [Given(@"^refunds\.create d'acme-payments porte les champs amount, entier en centimes, obligatoire, de 1 à 99 999 999, et currency, parmi EUR, USD$")]
    public async Task RefundsCreateCarriesItsFields() => await WriteOperationsAsync();

    /// <summary>The traffic counted of refunds.create, its divergences and its audit: the internal view, never the partner's.</summary>
    [Given(@"^la page interne de refunds\.create montre « (\d) (\d+) appels de recette » pour amount, « 0 écart contrat / trafic » et un audit « (\d) erreurs, (\d) avertissement »$")]
    public async Task TheInternalPageShows(string thousands, string units, int errors, int warnings)
    {
        traffic.AddRange([thousands + units, thousands + " " + units, thousands + "\u202F" + units, "appels"]);
        audit.AddRange([errors + " erreurs", warnings + " avertissement", "erreurs", "avertissement", "écart"]);
        Errors = errors;
        Warnings = warnings;
        await WriteOperationsAsync(int.Parse(thousands + units, CultureInfo.InvariantCulture));
        await WriteCatalogueAsync();
    }

    /// <summary>
    /// The dictionary is a real file of the team folder of payments-team (<c>.foundry/dictionaries/</c>), read back by the
    /// adapter of the team folder: « refundReason : motif métier interne » targets refundReason with that value, which the
    /// request of the example carries.
    /// </summary>
    [Given(@"^l'exemple « (\S+) » de refunds\.create, technique « ([^»]+) », relu le (\S+) par (\S+), de (\S+), avec le dictionnaire « ([^»]+) », rejoué avec succès dans Microcks$")]
    public async Task AVerifiedExampleWithADictionary(string example, string technique, string day, string reviewer, string team, string dictionary)
    {
        var (field, value) = (dictionary.Split(" : ")[0], dictionary.Split(" : ")[1]);
        var seeded = await SeedDictionaryAsync(team, field, value);
        Assert.Equal(field, seeded.Field);
        Assert.Equal([value], seeded.Values);
        internalTexts.AddRange([reviewer, team, dictionary, field, value]);
        Deliver(example, new ExampleAnswer(Techniques[technique], "201"), new ExampleReviewer(reviewer, At(day, "09:00")), passed: true, origin: "dictionary");
        requests.Add(new ImportedExampleRequest("POST /refunds", example, "POST", "/refunds", string.Empty,
            new Dictionary<string, string> { ["Content-Type"] = "application/json" },
            "{\"amount\":2500,\"currency\":\"EUR\",\"" + field + "\":\"" + value + "\"}"));
        await WriteOperationsAsync();
        await WriteCatalogueAsync();
    }

    [Given(@"^l'exemple « (\S+) » de refunds\.create, technique « ([^»]+) », relu le (\S+) par (\S+), de (\S+), rejoué avec succès dans Microcks$")]
    public async Task AVerifiedExample(string example, string technique, string day, string reviewer, string team)
    {
        internalTexts.AddRange([reviewer, team]);
        Deliver(example, new ExampleAnswer(Techniques[technique], "201"), new ExampleReviewer(reviewer, At(day, "09:00")), passed: true, origin: "traffic");
        await WriteCatalogueAsync();
    }

    [Given(@"^l'exemple « (\S+) » de refunds\.create, erreur (\d+), technique « ([^»]+) », relu le (\S+) par (\S+), de (\S+), rejoué avec succès dans Microcks$")]
    public async Task AVerifiedErrorExample(string example, string status, string technique, string day, string reviewer, string team)
    {
        internalTexts.AddRange([reviewer, team]);
        Deliver(example, new ExampleAnswer(Techniques[technique], status), new ExampleReviewer(reviewer, At(day, "09:00")), passed: true, origin: "contract");
        await WriteCatalogueAsync();
    }

    [Given(@"^l'exemple « (\S+) » de refunds\.create, accepté par la règle de (\S+), jamais relu$")]
    public async Task AnExampleTheRuleAccepted(string example, string team)
    {
        internalTexts.Add(team);
        Deliver(example, new ExampleAnswer("nominal", "201"), reviewer: null, passed: true, origin: "contract");
        await WriteCatalogueAsync();
    }

    [Given(@"^l'exemple « (\S+) » de refunds\.create, relu le (\S+) par (\S+), de (\S+), dont le dernier test dans Microcks a échoué$")]
    public async Task AReviewedExampleWhoseLastTestFailed(string example, string day, string reviewer, string team)
    {
        internalTexts.AddRange([reviewer, team]);
        Deliver(example, new ExampleAnswer("nominal", "201"), new ExampleReviewer(reviewer, At(day, "09:00")), passed: false, origin: "contract");
        await WriteCatalogueAsync();
    }

    [Given(@"^Inès, de (\S+), a ouvert (\S+) à Lumen Bank le (\S+) à (\S+)$")]
    public async Task InesOpened(string team, string api, string day, string time)
    {
        clock.Now = At(day, time);
        var move = new PartnerMove(new PartnerOpening(new ApiName(api), LumenBank.Id), PartnerDecisionKind.Opening);
        await new DecidePartnerOpeningUseCase(kept, companies, journal, clock, SignedInUser.ManagerOf(team))
            .HandleAsync(new DecidePartnerOpeningCommand(new PartnerDecisionId(Guid.NewGuid()), move, new PartnerDecider("Inès")), Token);
    }

    [Given(@"^une passe des vues des partenaires faite le (\S+) à (\S+)$")]
    [When(@"^une passe des vues des partenaires faite le (\S+) à (\S+)$")]
    public async Task APassOfThePartnerViews(string day, string time)
    {
        clock.Now = At(day, time);
        await new ProjectPartnerCataloguesUseCase(kept, PartnerContentOf.Of(operations), journal, companies, views).HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);
    }

    [When(@"^Léa, connectée par l'identité de Lumen Bank, ouvre la page de refunds\.create au « Portail partenaires »$")]
    [Given(@"^Léa lit la page de refunds\.create au « Portail partenaires »$")]
    public async Task LeaOpensThePage()
    {
        page = await ReadPageAsync(Lea(), Payments, Refunds);
        before = page;
        markdown = Write(page);
    }

    [When(@"^l'agent de Léa lit le Markdown de refunds\.create d'acme-payments, en français$")]
    public async Task LeasAgentReadsTheMarkdown()
    {
        page = await ReadPageAsync(Lea(), Payments, Refunds);
        markdown = Write(page);
    }

    [When(@"^l'agent de Léa lit l'index texte à la racine du portail partenaire, en français$")]
    public async Task LeasAgentReadsTheIndex() => index = await IndexAsync(Lea());

    [When(@"^Karim, de (\S+), lit la page de refunds\.create, son Markdown et l'index du portail partenaire$")]
    public async Task KarimReadsEverything(string team)
    {
        var karim = Internal("Karim", team);
        refusals.Add(await Assert.ThrowsAsync<NotAPartnerException>(() => ReadPageAsync(karim, Payments, Refunds)));
        // The address of the Markdown reads the page first, as the entry point does, then writes it.
        refusals.Add(await Assert.ThrowsAsync<NotAPartnerException>(async () => Write(await ReadPageAsync(karim, Payments, Refunds))));
        refusals.Add(await Assert.ThrowsAsync<NotAPartnerException>(() => IndexAsync(karim)));
    }

    [When(@"^payments-team rend acme-payments privée le (\S+) à (\S+)$")]
    public async Task PaymentsTeamMakesItPrivate(string day, string time) =>
        await visibilities.RecordAsync(new ApiName(Payments), new VisibilityDecisionId(Guid.NewGuid()),
            new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private),
                new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), At(day, time))), Token);

    [When(@"^Léa ouvre la page de (\S+) d'(\S+), puis celle de (\S+) d'(\S+)$")]
    public async Task LeaOpensTwoPages(string firstOperation, string firstApi, string secondOperation, string secondApi)
    {
        refusals.Add(await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ReadPageAsync(Lea(), firstApi, firstOperation)));
        refusals.Add(await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ReadPageAsync(Lea(), secondApi, secondOperation)));
    }

    [Then(@"^elle lit le champ (\S+), « ([^»]+) », « ([^»]+) »$")]
    public void SheReadsTheField(string name, string type, string rule)
    {
        var lines = FieldLines(Field(name));
        Assert.Equal(Line("ui.operations.type", type), lines[1]);
        Assert.Contains(rule, lines[2], StringComparison.Ordinal);
    }

    [Then(@"^elle lit l'exemple vérifié « (\S+) » avec la mention « ([^»]+) » et « ([^»]+) »$")]
    public void SheReadsTheVerifiedExample(string example, string technique, string reviewed)
    {
        var lines = ExampleLines(Example(example));
        Assert.Contains(technique, lines);
        Assert.Contains(reviewed, lines);
    }

    [Then(@"^elle y lit refunds\.create avec ses champs amount et currency$")]
    public void SheReadsTheOperationWithItsFields()
    {
        Assert.Equal((Payments, Refunds), (Page().Api, Page().Operation));
        Assert.Equal(["amount", "currency"], Page().Fields.Select(field => field.Name));
    }

    /// <summary>
    /// The page as the entry point answers it, every member and value: none names a traffic, a divergence or an audit, and
    /// none holds a count of the traffic or of the audit.
    /// </summary>
    [Then(@"^la page n'affiche aucun compte ni valeur de trafic, aucun écart contrat / trafic, aucun résumé d'audit$")]
    public void ThePageShowsNoTrafficNoDivergenceNoAudit()
    {
        var shown = Shown(Page());
        Assert.All(["traffic", "calls", "divergence", "audit", "owner", "repository", "reviewer", "reviewedBy", "origins", "provenance"],
            member => Assert.DoesNotContain("\"" + member, shown, StringComparison.OrdinalIgnoreCase));
        var written = shown + "\n" + string.Join('\n', PageLines(Page()));
        Assert.All([.. traffic, .. audit], text => Assert.DoesNotContain(text, written, StringComparison.Ordinal));
    }

    [Then(@"^la page ne cite ni « (\S+) » ni « (\S+) »$")]
    public void ThePageCitesNeither(string team, string repository)
    {
        var shown = Shown(Page());
        Assert.DoesNotContain(team, shown, StringComparison.Ordinal);
        Assert.DoesNotContain(repository, shown, StringComparison.Ordinal);
    }

    [Then(@"^le Markdown porte (\S+), « ([^»]+) », « ([^»]+) », et (\S+), « ([^»]+) »$")]
    public void TheMarkdownCarries(string first, string type, string rule, string second, string values)
    {
        var text = Markdown();
        Assert.Contains(Line("ui.operations.field", first), text, StringComparison.Ordinal);
        Assert.Contains(Line("ui.operations.type", type), text, StringComparison.Ordinal);
        Assert.Contains(rule, text, StringComparison.Ordinal);
        Assert.Contains(Line("ui.operations.field", second), text, StringComparison.Ordinal);
        Assert.Contains(values, text, StringComparison.Ordinal);
    }

    [Then(@"^il porte l'exemple « (\S+) », « ([^»]+) », et l'exemple « (\S+) », « ([^»]+) », chacun avec « ([^»]+) »$")]
    public void ItCarriesTheExamples(string first, string firstTechnique, string second, string secondTechnique, string reviewed)
    {
        var blocks = MarkdownLines();
        Assert.True(Follows(blocks, first, firstTechnique, reviewed), first + " is not written with its technique and its review");
        Assert.True(Follows(blocks, second, secondTechnique, reviewed), second + " is not written with its technique and its review");
    }

    /// <summary>
    /// Closed world: each line the page shows is in the Markdown, and each line of the Markdown is a line of the page or a
    /// word of Foundry: a heading, a fence, the announcement of a block, the preamble.
    /// </summary>
    [Then(@"^il dit les mêmes champs, règles et exemples que la page de refunds\.create, et rien d'autre$")]
    public void ItSaysTheSameAsThePage()
    {
        var shown = PageLines(Page());
        var lines = MarkdownLines();
        Assert.All(shown, line => Assert.Contains(line, lines));
        var words = new[] { French.Text("operation.context.contract"), Normalized(French.Text("partner.context.preamble")) };
        Assert.All(lines, line => Assert.True(
            shown.Contains(line) || words.Contains(line) || line.StartsWith('#') || line.StartsWith("```", StringComparison.Ordinal),
            "the Markdown says what the page does not: " + line));
    }

    [Then(@"^il n'y trouve aucun compte de trafic, écart, résumé d'audit, ni « (\S+) » ni « (\S+) »$")]
    public void ItFindsNoInternalData(string team, string repository)
    {
        var text = Markdown();
        Assert.All([.. traffic, .. audit, team, repository], marker => Assert.DoesNotContain(marker, text, StringComparison.Ordinal));
    }

    /// <summary>The Markdown as the agent reads it, every line, blank ones included, and the line break it ends with.</summary>
    [Then(@"^le Markdown s'écrit exactement ainsi, lignes vides comprises :$")]
    public void TheMarkdownIsWrittenExactly(string expected) => Assert.Equal(expected + "\n", Markdown());

    /// <summary>The index as the agent reads it, every line, blank ones included, and the line break it ends with.</summary>
    [Then(@"^l'index s'écrit exactement ainsi, lignes vides comprises :$")]
    public void TheIndexIsWrittenExactly(string expected) => Assert.Equal(expected + "\n", Index());

    [Then(@"^l'index pointe vers le Markdown de refunds\.create d'acme-payments, « (\S+) »$")]
    public void TheIndexPointsTo(string address)
    {
        Assert.StartsWith("# ", Index(), StringComparison.Ordinal);
        Assert.Contains("](" + address + ")", Index(), StringComparison.Ordinal);
    }

    [Then(@"^il ne cite ni (\S+), ni « (\S+) », ni « (\S+) »$")]
    public void TheIndexCitesNeither(string api, string team, string repository) =>
        Assert.All([api, team, repository, .. internalTexts], marker => Assert.DoesNotContain(marker, Index(), StringComparison.Ordinal));

    [Then(@"^elle lit « ([^»]+) » pour l'exemple « (\S+) »$")]
    public void SheReadsTheReviewOf(string reviewed, string example) => Assert.Contains(reviewed, ExampleLines(Example(example)));

    [Then(@"^ni « (\S+) », ni « (\S+) », ni « ([^»]+) » n'apparaissent sur la page$")]
    public void NoneAppearsOnThePage(string reviewer, string team, string dictionary)
    {
        var shown = Shown(Page()) + string.Join('\n', PageLines(Page()));
        Assert.All([reviewer, team, dictionary, dictionary.Split(" : ")[1], "refundReason"], marker => Assert.DoesNotContain(marker, shown, StringComparison.Ordinal));
    }

    [Then(@"^la page de refunds\.create ne montre que les exemples « (\S+) » et « (\S+) »$")]
    public void ThePageShowsOnly(string first, string second) => Assert.Equal([first, second], Page().Examples.Select(example => example.Example));

    [Then(@"^le Markdown de refunds\.create ne cite ni « (\S+) » ni « ([^»]+) »$")]
    public void TheMarkdownCitesNeither(string first, string second)
    {
        Assert.Contains(Page().Examples[0].Example, Markdown(), StringComparison.Ordinal);
        Assert.DoesNotContain(first, Markdown(), StringComparison.Ordinal);
        Assert.DoesNotContain(second, Markdown(), StringComparison.Ordinal);
    }

    [Then(@"^les trois lui sont refusés comme à une personne d'aucune entreprise partenaire$")]
    public void TheThreeAreRefused()
    {
        Assert.Equal(3, refusals.Count);
        Assert.All(refusals, refusal => Assert.Equal(NotAPartnerException.Reason, refusal.Message));
    }

    [Then(@"^la page et le Markdown de refunds\.create répondent « (.+) », comme ceux d'une API inexistante$")]
    public async Task ThePageAndTheMarkdownAnswerNotFound(string notFound)
    {
        Assert.NotNull(before);
        var closed = await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ReadPageAsync(Lea(), Payments, Refunds));
        var markdownClosed = await Assert.ThrowsAsync<PartnerPageNotFoundException>(async () => Write(await ReadPageAsync(Lea(), Payments, Refunds)));
        var missing = await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ReadPageAsync(Lea(), "acme-inexistante", Refunds));
        Assert.All([closed, markdownClosed, missing], refusal => Assert.Equal(notFound, French.Text(refusal.Message)));
    }

    [Then(@"^l'index du portail partenaire ne cite plus acme-payments$")]
    public async Task TheIndexNoLongerCitesIt()
    {
        index = await IndexAsync(Lea());
        Assert.StartsWith("# ", Index(), StringComparison.Ordinal);
        Assert.DoesNotContain(Payments, Index(), StringComparison.Ordinal);
    }

    [Then(@"^les deux adresses répondent la même page « (.+) », sans aucun nom$")]
    public void BothAnswerTheSamePage(string notFound)
    {
        Assert.Equal(2, refusals.Count);
        Assert.All(refusals, refusal => Assert.Equal(notFound, French.Text(refusal.Message)));
        Assert.All(refusals, refusal => Assert.DoesNotContain("acme", refusal.Message, StringComparison.Ordinal));
    }

    private int Errors { get; set; }

    /// <summary>A dictionary of the team folder of the team, written as a team keeps it, and read back as its adapter reads it.</summary>
    private async Task<TeamDictionary> SeedDictionaryAsync(string team, string field, string value)
    {
        var teamSpaces = Path.Combine(directory, "team-spaces");
        var dictionaries = Directory.CreateDirectory(Path.Combine(teamSpaces, team, ".foundry", "dictionaries"));
        await File.WriteAllTextAsync(Path.Combine(dictionaries.FullName, "refund-reasons.csv"), field + "\n" + value + "\n", Token);
        return Assert.Single(await new FileSystemTeamFolder(teamSpaces).ReadDictionariesAsync(new TeamSpaceId(team), Token));
    }

    private int Warnings { get; set; }

    private void Deliver(string example, ExampleAnswer answer, ExampleReviewer? reviewer, bool passed, string origin) =>
        examples.Add(new DeliveredApiExample(
            new ExampleOfOperation(new OperationKey("POST /refunds"), example),
            new ExampleTrace(new ExampleMaking(answer, new ValueList<string>([origin])),
                new ExampleProof(new ExampleEndorsement(reviewer, passAt.AddDays(-1)), new ExampleReplay(passed ? ReplayOutcome.Passed : ReplayOutcome.Failed, passAt.AddHours(-1))))));

    /// <summary>The internal view of the last pass: acme-payments with its owner, its repository, its audit, its divergences and its examples.</summary>
    private async Task WriteCatalogueAsync(string paymentsTeam = "payments-team", string repository = "payments-contracts", string ledgerTeam = "ledger-team")
    {
        var payments = new CatalogueEntry(new ServedApi(PaymentsApi, ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([new TeamSpaceId(paymentsTeam)]), new ImportOrigin(new ImportDate(passAt.AddDays(-2)), new RepositoryName(Forge.GitHub, "acme/" + repository))))
            .AuditedAs(Errors + Warnings > 0 ? CatalogueAudit.Succeeded(new AuditedPrint("sha256:payments"), new FindingCounts(Errors, Warnings), passAt) : CatalogueAudit.None)
            .ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), passAt))
            .ExaminedAs(ApiExamples.Of(examples));
        var ledger = new CatalogueEntry(new ServedApi(LedgerApi, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(ledgerTeam)]), new ImportDate(null)));
        await catalogue.WriteAsync(InternalCatalogue.Of([payments, ledger], passAt), Token);
    }

    /// <summary>The operations of acme-payments kept beside the internal view, the traffic counted of them and the requests of its examples.</summary>
    private async Task WriteOperationsAsync(int calls = 0)
    {
        var counted = calls > 0 ? Calls = calls : Calls;
        await operations.WriteAsync(PaymentsApi, new CatalogueOperationDescription(
            [
                new CatalogueOperation("POST /refunds", Refunds, "remboursements",
                [
                    new CatalogueField("amount", "body", new CatalogueFieldType("integer", null, null, "centimes"), true,
                        new CatalogueFieldRules([], new CatalogueBound("1", false), new CatalogueBound("99999999", false), null, null, null, null, null)),
                    new CatalogueField("currency", "body", new CatalogueFieldType("string", null, null, null), true,
                        new CatalogueFieldRules(["EUR", "USD"], null, null, null, null, null, null, null)),
                ]),
            ]),
            new OperationsTraffic(passAt, counted > 0 ? [new OperationTraffic("POST /refunds", counted, [new FieldTraffic("amount", counted)])] : []),
            [.. requests], Token);
    }

    private int Calls { get; set; }

    private async Task<PartnerOperationViewModel> ReadPageAsync(ClaimsPrincipal person, string api, string operation) =>
        await new ReadPartnerOperationUseCase(views, Rights(person)).HandleAsync(new ReadPartnerOperationQuery(api, operation), Token);

    private static string Write(PartnerOperationViewModel read) =>
        new WritePartnerOperationContextUseCase(Wording).Handle(new WritePartnerOperationContextQuery(read, Language.French));

    private async Task<string> IndexAsync(ClaimsPrincipal person) =>
        await new WritePartnerIndexUseCase(views, companies, Rights(person), Wording).HandleAsync(new WritePartnerIndexQuery(Language.French), Token);

    private PartnerOperationViewModel Page() => page ?? throw new InvalidOperationException("no page was read");

    private string Markdown() => Normalized(markdown ?? throw new InvalidOperationException("no Markdown was read"));

    private string Index() => index ?? throw new InvalidOperationException("no index was read");

    private List<string> MarkdownLines() => [.. Markdown().Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)];

    private CatalogueField Field(string name) => Assert.Single(Page().Fields, field => field.Name == name);

    private PartnerExampleViewModel Example(string name) => Assert.Single(Page().Examples, example => example.Example == name);

    /// <summary>Every line the page shows: the API, the operation, each field, each example, as the page writes them.</summary>
    private static List<string> PageLines(PartnerOperationViewModel shown) =>
    [
        shown.Api,
        French.Text("ui.partnerPortal.version", shown.Version),
        French.Text("ui.partnerPortal.verified", shown.VerifiedAt.ToString(Day, CultureInfo.InvariantCulture)),
        shown.Operation,
        .. shown.Key != shown.Operation ? [shown.Key] : (string[])[],
        .. shown.Group is { } group ? [group] : (string[])[],
        .. shown.Description is { } description ? [description] : (string[])[],
        .. shown.Fields.SelectMany(FieldLines),
        .. shown.Examples.SelectMany(ExampleLines),
    ];

    /// <summary>« Champ : amount », « Type : entier en centimes », « Règle : requis · de 1 à 99 999 999 »: the words the page and the Markdown share.</summary>
    private static string[] FieldLines(CatalogueField field) =>
        [.. OperationContextWords.Field(field, null).Select(phrase => Normalized(Wording.Said(phrase, Language.French)))];

    /// <summary>« remboursement-partiel-25-eur », « nominal », « technique : valeurs limites », « relu par l'équipe propriétaire le 2027-01-05 ».</summary>
    private static string[] ExampleLines(PartnerExampleViewModel example) =>
    [
        example.Example,
        example.Kind == "nominal" ? French.Text("ui.operations.examples.nominal") : French.Text("ui.operations.examples.error", example.Status ?? string.Empty),
        French.Text("ui.operations.examples.technique", French.TextOr("ui.partnerPortal.technique." + example.Technique, example.Technique)),
        example.ReviewedAt is { } at
            ? French.Text("ui.partnerPortal.example.reviewed", at.ToString(Day, CultureInfo.InvariantCulture))
            : French.Text("ui.partnerPortal.example.reviewedUndated"),
    ];

    /// <summary>Whether, in this order, the lines hold the name of the example, then its technique, then its review.</summary>
    private static bool Follows(List<string> lines, string example, string technique, string reviewed)
    {
        var at = lines.IndexOf(example);
        return at >= 0 && lines.Skip(at).Take(4).Contains(technique) && lines.Skip(at).Take(4).Contains(reviewed);
    }

    /// <summary>The page as the entry point serializes it: its members in camel case and its values.</summary>
    private static string Shown(PartnerOperationViewModel shown) =>
        JsonSerializer.Serialize(shown, AsAnswered);

    private static string Line(string label, string text) => French.Text("operation.context.line", French.Text(label), text);

    private static string Normalized(string text) => text.Replace('\u202F', ' ').Replace('\u00A0', ' ');

    private static ClaimsUserAuthorization Rights(ClaimsPrincipal person) =>
        new(() => person, "foundry-admins", () => PartnersOf.Federated(LumenBank, LumenIssuer), () => Domain.Access.InstanceRights.Undecided);

    private static ClaimsPrincipal Internal(string name, string team) =>
        new(new ClaimsIdentity([new Claim("preferred_username", name), new Claim("groups", team)], "Bearer", "preferred_username", "groups"));

    /// <summary>Léa, signed in through « Se connecter avec Lumen Bank »: the federated issuer and her company in her groups.</summary>
    private static ClaimsPrincipal Lea() =>
        new(new ClaimsIdentity(
            [new Claim("preferred_username", "Léa"), new Claim("iss", LumenIssuer), new Claim("groups", "partner:lumen-bank")],
            "Bearer", "preferred_username", "groups"));

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
