// Bindings of api-context.feature: the index of the catalogue and the context of an API for an agent, at the use-case level
// (EP-002-S02, FR-201, FR-202, NFR-02, NFR-03, NFR-05). The internal view is the document the last pass of the projection
// kept (KeptCatalogue) with the operations it kept of each API (KeptOperations): names, counts and dates only, as the
// projection writes them. The index reads the catalogue (ReadCatalogueUseCase), then writes it (WriteCatalogueIndexUseCase);
// the Markdown of an API reads its page (ReadApiOperationUseCase) and the catalogue, then writes them
// (WriteApiContextUseCase), as the entry point composes them, with the words of the message files
// (MessagesOperationContextWording). The private records of a team are held here and nowhere a use case of the catalogue
// reads them: the internal view holds none. The real routes are walked by Foundry.IntegrationTest (CatalogueIndexEntryTest);
// the fiche rendered in HTML is compared with the Markdown by the test of coherence (ApiContextParityTest and its web UI
// half). The clocks of the pass and of the reading are fixed; the hours are written in UTC.
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;
using Reqnroll;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "api-context")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class ApiContextSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";
    private const string ApiAddress = "/api/portal/apis/";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);

    private readonly List<CatalogueEntry> entries = [];
    private readonly KeptOperations operations = new();
    private readonly InstanceClock readClock = new();
    private readonly List<string> privateTexts = [];
    private DateTimeOffset passAt = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private ApiSpecification? specified;
    private CatalogueViewModel? catalogue;
    private ApiOperationViewModel? page;
    private string? index;
    private string? markdown;

    [Given(@"^une vue interne du catalogue de (\d+) API, dont (\S+)$")]
    public void AnInternalViewOf(int count, string name)
    {
        entries.Add(Entry(ApiIdentity.Of(name, "2.3.0"), "payments-team"));
        for (var other = 2; other <= count; other++)
        {
            entries.Add(Entry(ApiIdentity.Of($"acme-api-{other:00}", "1.0.0"), $"team-{other % 5}"));
        }
    }

    [Given(@"^(\S+) de (\S+), version (\S+), (\d+) écart contrat / trafic, (\d+) exemples, audit à (\d+) erreur et (\d+) avertissements, (\d+) opérations$")]
    public void AnApiWithItsFacts(string name, string team, string version, int divergences, int examples, int errors, int warnings, int count) =>
        specified = new ApiSpecification(ApiIdentity.Of(name, version), team, divergences, examples, new FindingCounts(errors, warnings), count);

    [Given(@"^la passe du catalogue du " + Day + " à " + Time + @" a vérifié ses écarts et audité son contrat, et le dernier de ses exemples a été livré le " + Day + "$")]
    public void ThePassDatedItsFacts(string day, string time, string delivered)
    {
        passAt = At(day, time);
        var api = Specified();
        entries.Add(Entry(api.Api, api.Team)
            .ObservedAs(TrafficDivergences.Of(new DivergenceCounts(api.Divergences, 0, 0), passAt))
            .AuditedAs(CatalogueAudit.Succeeded(new AuditedPrint("sha256:acme-payments"), api.Audit, passAt))
            .ExaminedAs(ApiExamples.Of(Enumerable.Range(1, api.Examples).Select(rank => Example(rank, At(delivered, "16:30").AddMinutes(-rank + 1))))));
        operations.Describe(api.Api, Operations(api.Operations), null);
    }

    [Given("^le seuil d'ancienneté est de (\\d+) jours$")]
    public void TheStalenessThresholdIs(int days) => threshold = new StalenessThreshold(TimeSpan.FromDays(days));

    [Given(@"^(\S+) de (\S+), version (\S+), vérifiée pour la dernière fois le " + Day + " à " + Time + "$")]
    public void AnApiLastVerifiedOn(string name, string team, string version, string day, string time)
    {
        passAt = At(day, time);
        entries.Add(Entry(ApiIdentity.Of(name, version), team));
        operations.Describe(ApiIdentity.Of(name, version), Operations(2), null);
    }

    /// <summary>
    /// The private records of a team space, and the detail of its audit, which stays with the owner team: none is an input of
    /// the internal view, which keeps the summary of the audit only (NFR-02).
    /// </summary>
    [Given(@"^(\S+) a le dictionnaire « ([^»]+) », la note de mémoire « ([^»]+) », la règle d'équipe « ([^»]+) », le skill « ([^»]+) » et le détail de son audit « ([^»]+) »$")]
    public void TheTeamHoldsPrivateRecords(string team, string dictionary, string memoryNote, string rule, string skill, string auditDetail)
    {
        Assert.Equal("payments-team", team);
        privateTexts.AddRange([dictionary, memoryNote, rule, skill, auditDetail]);
    }

    [Given(@"^(\S+) de (\S+), version (\S+), audit à (\d+) erreur et (\d+) avertissements$")]
    public void AnApiWithTheSummaryOfItsAudit(string name, string team, string version, int errors, int warnings)
    {
        var api = ApiIdentity.Of(name, version);
        entries.Add(Entry(api, team).AuditedAs(CatalogueAudit.Succeeded(new AuditedPrint("sha256:" + name), new FindingCounts(errors, warnings), passAt)));
        operations.Describe(api, Operations(2), null);
    }

    /// <summary>
    /// The recette traffic of the API as the pass keeps it: the calls of each operation and of each field, counted, never a
    /// value of a call (EP-001-S11).
    /// </summary>
    [Given(@"^la recette d'(\S+) a vu passer l'identifiant « ([^»]+) » et le montant « ([^»]+) », dont la passe n'a gardé que les comptes d'appels$")]
    public void TheRecetteTrafficWasCounted(string name, string identifier, string amount)
    {
        var api = entries.Single(entry => entry.Api.Identity.Name.Value == name).Api.Identity;
        var described = Operations(2);
        operations.Describe(api, described, new OperationsTraffic(passAt, [.. described.Operations.Select(operation => new OperationTraffic(operation.Key, 1284, [new FieldTraffic("amount", 1284)]))]));
        privateTexts.AddRange([identifier, amount]);
    }

    [When(@"^l'agent de Karim lit l'index texte à la racine du portail, en suivant le lien de la page catalogue$")]
    public async Task TheAgentReadsTheIndex()
    {
        readClock.Now = passAt.AddMinutes(40);
        await ReadIndex();
    }

    [When(@"^l'agent de Karim lit le Markdown d'(\S+) le " + Day + " à " + Time + "$")]
    public async Task TheAgentReadsTheMarkdownOfAnApi(string name, string day, string time)
    {
        readClock.Now = At(day, time);
        await ReadContext(new ApiName(name));
    }

    [When(@"^l'agent de Karim lit son Markdown le " + Day + " à " + Time + @", \d+ jours plus tard$")]
    public async Task TheAgentReadsItsMarkdown(string day, string time)
    {
        readClock.Now = At(day, time);
        await ReadContext(entries[^1].Api.Identity.Name);
    }

    /// <summary>The index, then the Markdown its entry of the API leads to; neither asks who reads it (Q2).</summary>
    [When(@"^l'agent de Karim, connecté pour checkout-team, lit l'index puis le Markdown d'(\S+)$")]
    public async Task TheAgentOfCheckoutReadsTheIndexThenTheMarkdown(string name)
    {
        readClock.Now = passAt.AddMinutes(40);
        await ReadIndex();
        await ReadContext(new ApiName(name));
    }

    [Then(@"^l'index porte (\d+) entrées, une par API$")]
    public void TheIndexHoldsOneEntryPerApi(int count)
    {
        var listed = IndexEntries().Select(entry => entry.Name).ToList();
        Assert.Equal(count, listed.Count);
        Assert.Equal(entries.Select(entry => entry.Api.Identity.Name.Value).Order(StringComparer.Ordinal), listed.Order(StringComparer.Ordinal));
    }

    [Then(@"^l'entrée d'(\S+) mène à son Markdown$")]
    public void TheEntryLeadsToTheMarkdown(string name) =>
        Assert.Equal(ApiAddress + name + "/context.md", Assert.Single(IndexEntries(), entry => entry.Name == name).Address);

    [Then(@"^il y lit l'équipe, la version, les écarts, les exemples et le résumé d'audit, chacun avec sa date :$")]
    public void TheFactsAreReadDated(Table facts)
    {
        var lines = facts.Rows.ToDictionary(row => row["fait"], row => row["ligne du Markdown"]);
        Assert.Contains(Blocks(), block => block.Contains(lines["équipe et version"]));
        Assert.All(["écarts", "exemples", "audit"], fact => Assert.Contains(lines[fact], Outside()));
    }

    [Then(@"^il y trouve un lien vers le Markdown de chacune des (\d+) opérations$")]
    public void ALinkLeadsToTheMarkdownOfEachOperation(int count)
    {
        var name = Page().Api.Name.Value;
        var linked = OperationLinks().Select(match => Uri.UnescapeDataString(match.Groups["operation"].Value)).ToList();
        Assert.Equal(count, linked.Count);
        Assert.All(OperationLinks(), match => Assert.Equal(name, Uri.UnescapeDataString(match.Groups["api"].Value)));
        Assert.Equal(Page().Operations.Select(operation => operation.Operation), linked);
    }

    /// <summary>
    /// The fiche of the API reads its card in the catalogue (team, version, divergences, examples, audit) and its page (the
    /// card line, the date of the last verification): the Markdown writes the same values with the same dates, with the words
    /// of the fiche (ui.catalogue.*, ui.operations.*), the hours in UTC. ApiContextParityTest and its web UI half compare it
    /// with the fiche rendered in HTML.
    /// </summary>
    [Then(@"^le Markdown porte les mêmes équipe, version, écarts, exemples et résumé d'audit que la fiche HTML d'(\S+), chacun avec la même valeur et la même date$")]
    public void TheMarkdownCarriesTheFactsOfTheFiche(string name)
    {
        var card = Assert.Single(Catalogue().Apis, api => api.Api.Name.Value == name);
        var divergences = card.Divergences;
        var examples = card.Examples;
        var audit = card.Audit;
        Assert.Contains(Blocks(), block => block.Contains(French.Text("ui.operations.card.line", string.Join(", ", card.Owner.Teams.Select(team => team.Value)), card.Api.Version.Value)));
        Assert.Contains(
            French.Text("api.context.on",
                French.Text("ui.catalogue.divergences.checked", French.Text("ui.catalogue.divergences.none"), French.Text("ui.catalogue.verified", French.Text("ui.catalogue.age.minutes", Whole((int)(divergences.Age ?? TimeSpan.Zero).TotalMinutes)))),
                Utc(divergences.CheckedAt)),
            Outside());
        Assert.Contains(French.Text("ui.catalogue.examples.dated", French.Text("ui.catalogue.examples.many", Whole(examples.Reviewed)), DayOf(examples.DeliveredAt)), Outside());
        Assert.Contains(
            French.Text("ui.catalogue.audit.summary", French.Text("ui.catalogue.audit.errors.zero", Whole(audit.Errors ?? -1)),
                French.Text("ui.catalogue.audit.warnings.many", Whole(audit.Warnings ?? -1)), DayOf(audit.AuditedAt), TimeOf(audit.AuditedAt) + " UTC"),
            Outside());
    }

    [Then(@"^il porte l'équipe (\S+)$")]
    public void ItCarriesTheTeam(string team) =>
        Assert.Contains(Blocks(), block => block.Contains(French.Text("ui.operations.card.line", team, Page().Api.Version.Value)));

    [Then(@"^il porte la date de la dernière vérification et la mention « ancienne », comme la fiche$")]
    public void ItCarriesTheDateAndStale()
    {
        Assert.True(Page().Stale);
        Assert.Equal(passAt, Page().VerifiedAt);
        Assert.Contains(French.Text("ui.operations.stale", French.Text("ui.operations.verified", Utc(passAt))), Outside());
    }

    [Then(@"^il n'y trouve ni le dictionnaire, ni la note de mémoire, ni les règles d'équipe, ni le skill, ni le détail d'audit de (\S+), ni valeur brute de trafic$")]
    public void NoPrivateRecordAppears(string team)
    {
        Assert.Contains(Blocks(), block => block.Any(line => line.StartsWith(team + " · ", StringComparison.Ordinal)));
        Assert.Equal(7, privateTexts.Count);
        Assert.All(privateTexts, text =>
        {
            Assert.DoesNotContain(text, Index(), StringComparison.Ordinal);
            Assert.DoesNotContain(text, Markdown(), StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// The summary of the audit as the fiche writes it (« audit : 0 erreur, 2 avertissements · audité le … »): its counts in the
    /// order the step names them, on the one line of the audit; the index says nothing of the audit.
    /// </summary>
    [Then(@"^il y lit seulement le résumé d'audit « ([^»]+) »$")]
    public void OnlyTheSummaryOfTheAuditIsRead(string summary)
    {
        var line = Assert.Single(Outside(), text => text.StartsWith("audit : ", StringComparison.Ordinal));
        var counts = summary.Split(" · ");
        Assert.True(line.IndexOf(counts[0], StringComparison.Ordinal) is >= 0 and var first && line.IndexOf(counts[1], first, StringComparison.Ordinal) > first, line);
        Assert.DoesNotContain("audit", Index(), StringComparison.Ordinal);
    }

    private async Task ReadIndex()
    {
        catalogue = await ReadCatalogue();
        index = new WriteCatalogueIndexUseCase(new MessagesOperationContextWording()).Handle(new WriteCatalogueIndexQuery(catalogue, Language.French));
    }

    /// <summary>The address of the Markdown of an API, as the entry point serves it: its page, the catalogue, then the Markdown.</summary>
    private async Task ReadContext(ApiName name)
    {
        page = await new ReadApiOperationUseCase(Kept(), operations, new CatalogueFreshness(threshold, readClock), new Uri("https://microcks.acme.internal"), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiOperationQuery(name, null), TestContext.Current.CancellationToken);
        catalogue = await ReadCatalogue();
        markdown = new WriteApiContextUseCase(new MessagesOperationContextWording()).Handle(new WriteApiContextQuery(catalogue, page, Language.French));
    }

    private Task<CatalogueViewModel> ReadCatalogue() =>
        new ReadCatalogueUseCase(Kept(), operations, threshold, readClock, SignedInUser.MemberOf()).HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);

    private KeptCatalogue Kept() => new(InternalCatalogue.Of(CatalogueEntries.Of(entries, []), new CataloguePass(passAt, VersionComparisons.None)));

    private ApiSpecification Specified() => specified ?? throw new InvalidOperationException("no API was specified");

    private CatalogueViewModel Catalogue() => catalogue ?? throw new InvalidOperationException("no catalogue was read");

    private ApiOperationViewModel Page() => page ?? throw new InvalidOperationException("no page was read");

    private string Index() => index ?? throw new InvalidOperationException("no index was read");

    private string Markdown() => markdown ?? throw new InvalidOperationException("no Markdown was read");

    private static CatalogueEntry Entry(ApiIdentity api, string team) =>
        new(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero))));

    /// <summary>The operations the pass kept: refunds.create, then as many others as the API has.</summary>
    private static CatalogueOperationDescription Operations(int count) => new(
    [
        new CatalogueOperation("POST /refunds", "refunds.create", "remboursements", [new("amount", "body", new("integer", null, null, null), true, NoRule)]),
        .. Enumerable.Range(2, count - 1).Select(rank => new CatalogueOperation($"GET /payments/{rank}", $"payments.read{rank:00}", "paiements", [])),
    ]);

    private static DeliveredApiExample Example(int rank, DateTimeOffset deliveredAt) => new(
        new ExampleOfOperation(new OperationKey("POST /refunds"), $"remboursement-{rank:00}"),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", "201"), ["dictionary"]), new ExampleEndorsement(new ExampleReviewer("Inès Garnier", deliveredAt.AddHours(-7)), deliveredAt)));

    /// <summary>The entries of the index: each line « - [name](address): notes » of the llms.txt format.</summary>
    private List<(string Name, string Address)> IndexEntries() =>
        [.. Index().Split('\n').Select(line => IndexEntry().Match(line)).Where(match => match.Success)
            .Select(match => (match.Groups["name"].Value, match.Groups["address"].Value))];

    private List<Match> OperationLinks() => [.. OperationLink().Matches(Markdown()).Cast<Match>()];

    private List<IReadOnlyList<string>> Blocks() => MarkdownBlocks.Of(Markdown()).Blocks;

    private List<string> Outside() => MarkdownBlocks.Of(Markdown()).Outside;

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static string Utc(DateTimeOffset? at) => at?.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";

    private static string DayOf(DateTimeOffset? at) => at?.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string TimeOf(DateTimeOffset? at) => at?.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string Whole(int count) => count.ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^- \[(?<name>[^\]]+)\]\((?<address>[^)]+)\)")]
    private static partial Regex IndexEntry();

    [GeneratedRegex(@"\]\(/api/portal/apis/(?<api>[^/)]+)/operations/(?<operation>[^/)]+)/context\.md\)")]
    private static partial Regex OperationLink();

    /// <summary>What the scenario says of the API before the pass dates its facts.</summary>
    private sealed record ApiSpecification(ApiIdentity Api, string Team, int Divergences, int Examples, FindingCounts Audit, int Operations);

    /// <summary>The operations, and the traffic counted of them, the last pass kept of each API.</summary>
    private sealed class KeptOperations : IKeptApiOperationsGateway
    {
        private readonly Dictionary<ApiIdentity, (CatalogueOperationDescription Described, OperationsTraffic? Traffic)> kept = [];

        public void Describe(ApiIdentity api, CatalogueOperationDescription described, OperationsTraffic? traffic) => kept[api] = (described, traffic);

        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult(kept.TryGetValue(api, out var found) ? found.Described : null);

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult(kept.TryGetValue(api, out var found) ? found.Traffic : null);

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
    }
}
