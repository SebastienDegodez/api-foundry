using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
// Bindings of api-changes.feature: the comparison of a proposed version at the use-case level (EP-003-S02, FR-301,
// NFR-03). A pass of the projection (ProjectCatalogueUseCase) reads the APIs of Microcks with their owner through the real
// API ownership rule, the pull requests open on the bound repositories through Test design's IRepositoryPullRequestsGateway, what
// each proposed text is through Contract governance's ContractIdentities, the text in force through
// RetrieveImportedContractUseCase, and compares them through Contract governance's ContractCompatibilities (diff.classifier v1, the real
// shape reader on the reference contracts of tests/Resources/reference/api-changes/). Karim reads the « Changements »
// page (ReadApiChangesUseCase) and the catalogue (ReadCatalogueUseCase). Microcks, the bindings, the forge and the store
// are the in-memory doubles of ProposedVersionSources; the clock of each pass is fixed by its step. The dates are read in
// UTC.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.UnitTest.Catalogue;
using Reqnroll;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.ApiChanges;

[Binding]
[Scope(Tag = "api-changes")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ApiChangesSteps
{
    private const string Day = "yyyy-MM-dd";
    private const string DayAndTime = "yyyy-MM-dd 'à' HH:mm";
    private const string FirstVersion = "première version, rien à comparer";
    private const string PaymentsApi = "acme-payments";

    private static readonly Dictionary<string, string> Verdicts = new()
    {
        ["breaking"] = "cassant",
        ["compatible"] = "compatible",
        ["risky"] = "risqué pour les clients",
    };

    // What a step says a proposed version, or a later commit of its pull request, changes: the reference contract that
    // changes exactly that (tests/Resources/reference/api-changes/). A text the steps do not know fails the scenario.
    private static readonly Dictionary<string, string> Proposals = new()
    {
        ["acme-payments v3.0.0, qui retire reason de la réponse de refunds.create, ajoute metadata, facultatif, à sa requête et ajoute la valeur PARTIALLY_REFUNDED à l'énumération status de refunds.get"] = "acme-payments-3.0.0.yaml",
        ["ne modifie que la description de l'API"] = "acme-payments-3.0.0-description.yaml",
        ["ajoute currency, obligatoire, à la requête de refunds.create"] = "acme-payments-3.0.0-operation.yaml",
    };

    private readonly ProposedVersionSources sources = new();
    private readonly PassTime clock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ReadApiChangesUseCase readChanges;
    private readonly ReadCatalogueUseCase readCatalogue;
    private readonly Dictionary<string, ApiChangesViewModel> pagesAfterPass = [];
    private bool passed;
    private ApiChangesViewModel? pageBeforeLastPass;
    private CatalogueViewModel? catalogueBeforeLastPass;
    private ApiChangesViewModel? opened;
    private CatalogueViewModel? catalogue;

    public ApiChangesSteps()
    {
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                sources),
            sources,
            clock,
            NoProposedApis.Instance);
        readChanges = new ReadApiChangesUseCase(sources, new Foundry.UnitTest.Catalogue.NoKeptOperations(), new Foundry.UnitTest.MigrationGuides.KeptReviews(), new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System), SignedInUser.MemberOf());
        readCatalogue = new ReadCatalogueUseCase(sources, new Foundry.UnitTest.Catalogue.NoKeptOperations(), new StalenessThreshold(TimeSpan.FromDays(7)), clock, SignedInUser.MemberOf());
    }

    [Given(@"^l'administrateur lie le dépôt « (\S+) » à (\S+)$")]
    public void TheAdministratorBindsTheRepository(string repository, string team) =>
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, repository)));

    [Given(@"^(\S+) v(\S+) importée dans Microcks le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) par l'importeur du dépôt « (\S+) »$")]
    [Given(@"^(\S+) v(\S+) importée dans Microcks le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) par l'importeur du dépôt « (\S+) », lié à aucune équipe$")]
    public void AnApiImportedByTheImporterOf(string name, string version, string day, string time, string repository) =>
        sources.Import(
            new ImportedApi(ApiIdentity.Of(name, version), [Repository(repository)], []) { ImportedAt = At(day, time) },
            Reference(name, version));

    // Without « qui … », the reference contract of that name and version; with it, the reference contract that changes
    // exactly what the step says (Proposals).
    [Given(@"^la PR n°(\d+) ouverte sur le dépôt « (\S+) », de tête « (\w+) », modifie le fichier de contrat « (\S+) » pour proposer (\S+) v([^\s,]+)$")]
    public void APullRequestProposesAVersion(int number, string repository, string head, string path, string name, string version) =>
        sources.Open(Repository(repository), number, head, path, Reference(name, version));

    [Given(@"^la PR n°(\d+) ouverte sur le dépôt « (\S+) », de tête « (\w+) », modifie le fichier de contrat « (\S+) » pour proposer (\S+ v\S+, qui .+)$")]
    public void APullRequestProposesADescribedVersion(int number, string repository, string head, string path, string proposal) =>
        sources.Open(Repository(repository), number, head, path, ReferenceText(Proposed(proposal)));

    [Given(@"^aucune PR n'est ouverte sur le dépôt « (\S+) »$")]
    public void NoPullRequestIsOpenOn(string repository) => sources.NoneOpenOn(Repository(repository));

    [Given(@"^la PR n°(\d+) reçoit le commit « (\w+) », qui (.+)$")]
    public void APullRequestReceivesACommit(int number, string head, string change) =>
        sources.Push(number, head, ReferenceText(Proposed(change)));

    [Given(@"^la PR n°(\d+) est fermée sans être fusionnée$")]
    public void APullRequestIsClosedWithoutMerge(int number) => sources.End(number, new PullRequestOutcome(PullRequestState.Closed, null));

    [Given(@"^la PR n°(\d+) est fusionnée le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void APullRequestIsMerged(int number, string day, string time) =>
        sources.End(number, new PullRequestOutcome(PullRequestState.Merged, At(day, time)));

    [Given(@"^une passe du catalogue faite le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    [When(@"^une passe du catalogue est faite le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task APassOfTheCatalogue(string day, string time)
    {
        // What Karim would have read, through the queries, just before this pass; nothing before the first one.
        pageBeforeLastPass = passed ? (await PageOf(PaymentsApi)) : null;
        catalogueBeforeLastPass = passed ? (await Catalogue()) : null;
        clock.Now = At(day, time);
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        passed = true;
        pagesAfterPass[day + " à " + time] = (await PageOf(PaymentsApi));
    }

    [When(@"^Karim (?:ouvre|rouvre) la page « Changements » (?:d'|de )(\S+)$")]
    public async Task KarimOpensTheChangesPage(string name)
    {
        opened = (await PageOf(name));
    }

    [When(@"^Karim ouvre le catalogue$")]
    public async Task KarimOpensTheCatalogue()
    {
        catalogue = (await Catalogue());
    }

    [Then(@"^la page montre « (v\S+ → v\S+) »$")]
    public void ThePageShows(string versions) => Assert.Contains(versions, Compared(Opened()));

    // Compared as a set: the page groups the changes by operation, and the order within an operation is the algorithm's own.
    [Then(@"^sous (\S+), la page montre ces changements :$")]
    public void UnderTheOperationThePageShowsTheseChanges(string operation, DataTable expected) =>
        Assert.Equal(
            expected.Rows.Select(row => (row["changement"], row["classement"])).Order(),
            ChangesOf(Assert.Single(Assert.Single(Opened().Comparisons).Operations, changed => changed.Operation == operation)).Order());

    [Then(@"^la comparaison porte (?:toujours )?« (comparée le .+) »$")]
    public void TheComparisonIsDated(string dated) =>
        Assert.Equal(dated, "comparée le " + Text(Assert.Single(Opened().Comparisons).ComparedAt, DayAndTime));

    // Every change shown, one line each as the reference output writes it, with the verdict of the algorithm; compared as a
    // set of lines, since the page groups the changes by operation and the algorithm gives them in its own order.
    [Then(@"^chaque changement montré porte le classement que l'algorithme de la phase 1 lui donne$")]
    public void EveryChangeShownKeepsTheVerdictOfTheAlgorithm() =>
        Assert.Equal(
            File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "ApiChanges", "reference", "acme-payments-2.4.1-to-3.0.0.changes.txt"))
                .Where(line => line.Length > 0 && !line.StartsWith('#'))
                .Order(StringComparer.Ordinal),
            Assert.Single(Opened().Comparisons).Operations
                .SelectMany(operation => operation.Changes.Select(change =>
                    string.Join(" | ", operation.Key, change.Part, string.Join('.', change.Location), change.Kind, change.Value, change.Sign, change.Verdict)))
                .Order(StringComparer.Ordinal));

    // The catalogue Karim opened, or, after the « Changements » page, the catalogue as he would open it now.
    [Then(@"^le panneau « Changements récents » montre (?:toujours )?« (.+) »$")]
    public async Task TheRecentChangesPanelShows(string line)
    {
        Assert.Equal([line], Panel(catalogue ?? (await Catalogue())));
    }

    [Then(@"^le panneau « Changements récents » n'annonce plus « (\S+ v\S+ → v\S+) »$")]
    public async Task TheRecentChangesPanelNoLongerAnnounces(string comparison)
    {

        Assert.DoesNotContain(comparison, Panel(catalogue ?? (await Catalogue())).Select(Announced));
    }

    [Then(@"^la page montre « (v\S+ → v\S+) », avec les (\d+) changements de la passe du (\d{4}-\d{2}-\d{2} à \d{2}:\d{2})$")]
    public void ThePageShowsTheChangesOfThePass(string versions, int count, string pass)
    {
        var comparison = Assert.Single(Opened().Comparisons);
        Assert.Equal(versions, Versions(comparison));
        Assert.Equal(count, AllChangesOf(comparison).Count);
        Assert.Equal(AllChangesOf(Assert.Single(pagesAfterPass[pass].Comparisons)), AllChangesOf(comparison));
    }

    [Then(@"^la comparaison « (v\S+ → v\S+) » est retirée de la page « Changements » d'(\S+)$")]
    public async Task TheComparisonIsWithdrawnFromThePage(string versions, string name)
    {
        List<string> before = pageBeforeLastPass is null ? [] : Compared(pageBeforeLastPass);
        Assert.Contains(versions, before);
        Assert.DoesNotContain(versions, Compared((await PageOf(name))));
    }

    [Then(@"^la comparaison « (\S+ v\S+ → v\S+) » est retirée du panneau « Changements récents »$")]
    public async Task TheComparisonIsWithdrawnFromThePanel(string comparison)
    {
        List<string> before = catalogueBeforeLastPass is null ? [] : [.. Panel(catalogueBeforeLastPass).Select(Announced)];
        Assert.Contains(comparison, before);
        Assert.DoesNotContain(comparison, Panel((await Catalogue())).Select(Announced));
    }

    [Then(@"^la page montre « (v\S+ → v\S+) », marquée « (fusionnée le .+) »$")]
    public void ThePageShowsTheComparisonMerged(string versions, string merged) =>
        Assert.Equal(merged, Label(Assert.Single(Opened().Comparisons, comparison => Versions(comparison) == versions)));

    [Then(@"^la page ne montre plus « (v\S+ → v\S+) »$")]
    public void ThePageNoLongerShows(string versions) => Assert.DoesNotContain(versions, Compared(Opened()));

    [Then(@"^« v(\S+) → v(\S+) » reste gardée pour les seuls partenaires, le temps que la v2\.4\.1 soit servie$")]
    public async Task TheReplacedComparisonIsKept(string current, string proposed) =>
        Assert.Equal(new ComparedVersions(new ApiVersion(current), new ApiVersion(proposed)),
            Assert.Single((await sources.ReadAsync(TestContext.Current.CancellationToken))!.Comparisons.Replaced).Versions());

    [Then(@"^la page « Changements » d'(\S+) montre « (.+) »$")]
    public async Task TheChangesPageOfShows(string name, string shown)
    {
        Assert.Equal(shown, FirstVersionLabel((await PageOf(name))));
    }

    [Then(@"^le panneau « Changements récents » n'annonce pas (\S+)$")]
    public async Task TheRecentChangesPanelDoesNotAnnounce(string name)
    {

        Assert.DoesNotContain((await Catalogue()).RecentChanges, change => change.Api.Value == name);
    }

    [Then(@"^la page « Changements » (?:d'|de )(\S+) montre la comparaison « (v\S+ → v\S+) »$")]
    public async Task TheChangesPageOfShowsTheComparison(string name, string versions)
    {
        Assert.Contains(versions, Compared((await PageOf(name))));
    }

    [Then(@"^la page « Changements » de (\S+) est refusée car elle n'a pas de propriétaire$")]
    public async Task TheChangesPageIsRefused(string name) =>
        Assert.Equal(new ApiName(name), (await Assert.ThrowsAsync<ApiWithoutOwnerException>(() => PageOf(name))).Api);

    [Then(@"^la page « Changements » (?:d'|de )(\S+) ne montre aucune comparaison$")]
    public async Task TheChangesPageOfShowsNoComparison(string name)
    {
        Assert.Empty((await PageOf(name)).Comparisons);
    }

    private Task<ApiChangesViewModel> PageOf(string name) => readChanges.HandleAsync(new ReadApiChangesQuery(new ApiName(name)), TestContext.Current.CancellationToken);

    private Task<CatalogueViewModel> Catalogue() => readCatalogue.HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);

    private ApiChangesViewModel Opened() => opened ?? throw new InvalidOperationException("Karim has not opened the « Changements » page");

    private static List<string> Compared(ApiChangesViewModel page) => [.. page.Comparisons.Select(Versions)];

    private static string Versions(VersionComparisonViewModel comparison) => $"v{comparison.CurrentVersion} → v{comparison.ProposedVersion}";

    private static List<string> Panel(CatalogueViewModel catalogue) =>
        [.. catalogue.RecentChanges.Select(change =>
            $"{change.Api.Value} v{change.CurrentVersion} → v{change.ProposedVersion} · {change.Breaking} cassant · {Text(change.ComparedAt, Day)}")];

    /// <summary>The API and the versions of a line of the panel: « acme-payments v2.4.1 → v3.0.0 ».</summary>
    private static string Announced(string line) => line.Split(" · ")[0];

    private static string Label(VersionComparisonViewModel comparison) =>
        comparison.State == VersionComparisonViewModel.Merged && comparison.MergedAt is { } merged
            ? "fusionnée le " + Text(merged, DayAndTime)
            : comparison.State;

    private static string FirstVersionLabel(ApiChangesViewModel page) =>
        page.FirstVersion && page.Comparisons.Count == 0
            ? FirstVersion + " · importée le " + (page.ImportedAt is { } imported ? Text(imported, DayAndTime) : "date d'import inconnue")
            : $"{page.Comparisons.Count} comparaison(s), pas de première version";

    /// <summary>Each change of the operation as the page tells it, with the verdict of the algorithm in French.</summary>
    private static List<(string, string)> ChangesOf(OperationChangesViewModel operation) =>
        [.. operation.Changes.Select(change => (Described(change), Verdicts.GetValueOrDefault(change.Verdict, change.Verdict)))];

    private static List<string> AllChangesOf(VersionComparisonViewModel comparison) =>
        [.. comparison.Operations.SelectMany(operation => operation.Changes.Select(change =>
            $"{operation.Operation} · {Described(change)} · {change.Verdict}"))];

    // A property added to a request is optional when diff.classifier v1 finds it compatible, and required when it finds it
    // breaking: a property added as required to a request is breaking (contract-compatibility, rules of diff.classifier v1).
    private static string Described(ApiChangeViewModel change)
    {
        var field = change.Location.Count > 0 ? change.Location[^1] : string.Empty;
        var removed = change.Sign == "removed";
        return change.Kind switch
        {
            "property" when change.Part == "request" && removed => "champ " + field + " retiré de la requête",
            "property" when change.Part == "request" && change.Verdict == "compatible" => "champ facultatif " + field + " ajouté à la requête",
            "property" when change.Part == "request" && change.Verdict == "breaking" => "champ obligatoire " + field + " ajouté à la requête",
            "property" when change.Part == "request" => "champ " + field + " ajouté à la requête",
            "property" => "champ " + field + (removed ? " retiré de la réponse" : " ajouté à la réponse"),
            "enum-value" when change.Part == "request" => change.Value + (removed ? " retirée de" : " ajoutée à") + " l'énumération " + field + " de la requête",
            "enum-value" => change.Value + (removed ? " retirée de" : " ajoutée à") + " l'énumération " + field + " de la réponse",
            _ => $"{change.Kind} {change.Value} {change.Sign} ({change.Part} {string.Join('.', change.Location)})",
        };
    }

    private static RepositoryName Repository(string named) => new(Forge.GitHub, named);

    private static string Reference(string name, string version) => ReferenceText($"{name}-{version}.yaml");

    private static string Proposed(string described) =>
        Proposals.TryGetValue(described, out var file) ? file : throw new InvalidOperationException($"No reference contract changes « {described} »");

    private static string ReferenceText(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ApiChanges", "reference", file));

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static string Text(DateTimeOffset at, string format) => at.ToUniversalTime().ToString(format, CultureInfo.InvariantCulture);
}
