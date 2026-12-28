// Bindings of consumer-notices.feature: the notices to the consumers of a proposed version at the use-case level
// (EP-003-S06, FR-303, NFR-02). The internal view of the catalogue holds acme-payments v2.4.1, owned by payments-team, and
// the comparison a pass keeps once the pull request that proposes v3.0.0 is open; the traffic the last pass kept for
// v2.4.1 names the services seen calling each operation. Each team space is a folder of a temporary directory, its
// .foundry/services.yaml read by the real adapters of Team context; the notices are kept by the real file store in a
// temporary decisions directory. The pass then runs NotifyConsumerTeamsUseCase; Karim reads the « Changements » page
// (ReadApiChangesUseCase) and the notices of his team space (ReadConsumerNoticesUseCase), asserted on their read models.
// The dates are read in UTC.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.ConsumerNotices;

[Binding]
[Scope(Tag = "consumer-notices")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class ConsumerNoticesSteps : IDisposable
{
    private const string Api = "acme-payments";
    private const string Owner = "payments-team";

    // « acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, est touchée · 2026-12-09 11:05 »:
    // the API, the version in force, the version proposed, the operation, the service of the team that calls it, the date.
    private const string Notice = @"(\S+) v(\S+) → v(\S+) proposée : (\S+), appelée par (\S+), est touchée · (\d{4}-\d{2}-\d{2} \d{2}:\d{2})";

    // What payments-team keeps for itself (AC-03): none of it may leave it. MARQUEUR-SERVICE sits in its .foundry/services.yaml
    // and MARQUEUR-VALEUR-CHAMP, MARQUEUR-CORPS-REQUETE in the requests of the examples kept beside the operations: both are
    // read by the adapters the notices and the page go through, so that a leak of either fails the scenario.
    private static readonly string[] Markers =
    [
        "MARQUEUR-DICTIONNAIRE", "MARQUEUR-MEMOIRE", "MARQUEUR-REGLE", "MARQUEUR-SKILL", "MARQUEUR-AUDIT", "MARQUEUR-SERVICE", "MARQUEUR-VALEUR-CHAMP",
        "MARQUEUR-CORPS-REQUETE",
    ];

    private static readonly Dictionary<string, string> Keys = new(StringComparer.Ordinal)
    {
        ["refunds.create"] = "POST /refunds",
        ["methods.list"] = "GET /methods",
    };

    private static readonly DateTimeOffset Opened = new(2026, 12, 9, 11, 5, 0, TimeSpan.Zero);

    private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-consumer-notices-teams-");
    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-consumer-notices-decisions-");
    private readonly KeptCatalogue catalogue = new();
    private readonly KeptOperations operations = new();
    private readonly List<ChangedOperation> changes = [];
    private readonly List<OperationTraffic> traffic = [];
    private string inForce = "2.4.1";
    private ApiChangesViewModel? page;
    private ConsumerNoticeViewModel? opened;

    public void Dispose()
    {
        teamSpaces.Delete(recursive: true);
        decisions.Delete(recursive: true);
    }

    [Given(@"^acme-payments v(\S+) en vigueur, propriété de payments-team$")]
    public void TheVersionInForce(string version) => inForce = version;

    [Given(@"^(\S+) déclare (\S+) dans le dossier \.foundry de son espace, et (\S+) y déclare (\S+)$")]
    public void TheTeamsDeclareTheirServices(string team, string service, string otherTeam, string otherService)
    {
        Declare(team, service);
        Declare(otherTeam, otherService);
    }

    [Given(@"^acme-payments 3\.0\.0 proposée, qui touche (\S+), appelée dans le trafic de recette par (\S+) et (\S+)$")]
    public async Task TheProposedVersionTouchesAnOperationTwoServicesCall(string operation, string first, string second)
    {
        changes.Add(Breaking(operation, ["body", "customerId"], "required"));
        traffic.Add(Called(operation, (first, 2), (second, 1)));
        await ProposedAsync(Opened);
    }

    [When(@"^Karim ouvre la page « Changements » d'acme-payments$")]
    public async Task KarimOpensTheChangesPage() => page = await PageAsync(Api);

    [Then(@"^la colonne « Consommateurs vus dans le trafic » de la ligne (\S+) nomme (\S+) et (\S+)$")]
    public void TheColumnNamesTheServices(string operation, string first, string second) =>
        Assert.Equal(new[] { first, second }.Order(StringComparer.Ordinal), Row(page!, operation).Consumers);

    [Given(@"^acme-payments (\S+) en vigueur$")]
    public void TheVersionIsInForce(string version) => Assert.Equal(inForce, version);

    [Given(@"^(\S+) appelée dans le trafic de recette par (\S+), rattaché à (\S+)$")]
    public void AnOperationCalledByADeclaredService(string operation, string service, string team)
    {
        Assert.Contains(service, File.ReadAllText(ServicesFile(team)), StringComparison.Ordinal);
        traffic.Add(Called(operation, (service, 1)));
    }

    [Given(@"^acme-payments 3\.0\.0 rend (\S+) requis dans (\S+) \(changement cassant\)$")]
    public void TheProposedVersionRequiresAField(string field, string operation) => changes.Add(Breaking(operation, ["body", field], "required"));

    [When(@"^payments-team ouvre, le (\d{4}-\d{2}-\d{2}) à (\d{2}) h (\d{2}), la PR qui propose acme-payments 3\.0\.0$")]
    public async Task PaymentsTeamOpensThePullRequest(string day, string hours, string minutes) =>
        await ProposedAsync(DateTimeOffset.ParseExact($"{day} {hours}:{minutes}", "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));

    [Then(@"^l'espace de (\S+) montre l'avis « " + Notice + " » avant la fusion de cette PR$")]
    public async Task TheTeamSpaceShowsTheNoticeBeforeTheMerge(string team, string api, string current, string proposed, string operation, string service, string at)
    {
        opened = Assert.Single((await NoticesAsync(team)).Notices);
        AssertNotice(opened, api, (current, proposed), (operation, service), at);
        Assert.Equal(VersionComparisonViewModel.Proposed, Assert.Single((await PageAsync(Api)).Comparisons).State);
    }

    [Then(@"^l'avis renvoie à la page « Changements » d'acme-payments$")]
    public async Task TheNoticeLinksToTheChangesPage()
    {
        Assert.Equal(Api, opened!.Api);
        var comparison = Assert.Single((await PageAsync(opened.Api)).Comparisons);
        Assert.Equal((opened.CurrentVersion, opened.ProposedVersion), (comparison.CurrentVersion, comparison.ProposedVersion));
    }

    [Then(@"^la passe suivante, qui ne trouve rien de neuf, n'ajoute aucun second avis dans l'espace de (\S+)$")]
    public async Task TheNextPassAddsNoSecondNotice(string team)
    {
        await NotifyAsync();
        Assert.Equal(opened!.NoticedAt, Assert.Single((await NoticesAsync(team)).Notices).NoticedAt);
    }

    [Given(@"^payments-team, propriétaire d'acme-payments, a un dictionnaire, une mémoire, des règles, des skills et le détail de son dernier audit$")]
    public void TheOwnerKeepsItsPrivateContext()
    {
        var foundry = Path.Combine(teamSpaces.FullName, Owner, ".foundry");
        Write(Path.Combine(foundry, "services.yaml"), "services:\n  - MARQUEUR-SERVICE\n");
        operations.KeepRequest(new ImportedExampleRequest(Keys["refunds.create"], "remboursement-nominal", "POST", "/refunds", string.Empty,
            new Dictionary<string, string> { ["Content-Type"] = "application/json" }, "{\"customerId\":\"MARQUEUR-VALEUR-CHAMP\",\"note\":\"MARQUEUR-CORPS-REQUETE\"}"));
        Write(Path.Combine(foundry, "dictionaries", "remboursements.csv"), "value\nMARQUEUR-DICTIONNAIRE\nMARQUEUR-VALEUR-CHAMP\n");
        Write(Path.Combine(foundry, "rules", "audit.yaml"), "rules:\n  - id: MARQUEUR-REGLE\n");
        Write(Path.Combine(foundry, "skills", "remboursements", "SKILL.md"), "# MARQUEUR-SKILL\n");
        Write(Path.Combine(decisions.FullName, Owner, "memory.jsonl"), "{\"value\":\"MARQUEUR-MEMOIRE\",\"body\":\"MARQUEUR-CORPS-REQUETE\"}\n");
        Write(Path.Combine(decisions.FullName, Owner, "audits.json"), "{\"findings\":[{\"rule\":\"MARQUEUR-AUDIT\"}]}\n");
    }

    [Given(@"^(\S+) est appelée dans le trafic de recette par (\S+) \((\d+) appels\) et (\S+) \((\d+) appels\)$")]
    public void AnOperationCalledByTwoServices(string operation, string first, int firstCalls, string second, int secondCalls) =>
        traffic.Add(Called(operation, (first, firstCalls), (second, secondCalls)));

    [Given(@"^l'espace de (\S+) montre l'avis « " + Notice + " »$")]
    public async Task TheTeamSpaceShowsTheNotice(string team, string api, string current, string proposed, string operation, string service, string at)
    {
        changes.Add(Breaking("refunds.create", ["body", "customerId"], "required"));
        await ProposedAsync(Opened);
        opened = Assert.Single((await NoticesAsync(team)).Notices);
        AssertNotice(opened, api, (current, proposed), (operation, service), at);
    }

    [When(@"^Karim, de checkout-team, ouvre depuis cet avis la page « Changements » d'acme-payments$")]
    public async Task KarimOpensTheChangesPageFromTheNotice() => page = await PageAsync(opened!.Api);

    [Then(@"^l'avis et la colonne « Consommateurs vus dans le trafic » montrent seulement (\S+) et (\S+)$")]
    public void TheNoticeAndTheColumnShowOnlyTheServices(string first, string second)
    {
        var column = Row(page!, "refunds.create").Consumers;
        var noticed = Assert.Single(opened!.Operations).Services;
        Assert.Equal(new HashSet<string>([first, second]), column.ToHashSet());
        Assert.Equal([first], noticed);
    }

    [Then(@"^la colonne range (\S+) avant (\S+), par nom, sans trahir lequel appelle le plus$")]
    public void TheColumnRanksTheServicesByName(string first, string second) =>
        Assert.Equal([first, second], Row(page!, "refunds.create").Consumers);

    [Then(@"^aucun nombre d'appels, aucune valeur de champ ni corps de requête, aucun dictionnaire, mémoire, règle, skill ni détail d'audit de payments-team n'apparaît$")]
    public void NothingElseShows()
    {
        var shown = JsonSerializer.Serialize(opened) + JsonSerializer.Serialize(page);
        Assert.DoesNotMatch(Calls(), shown);
        Assert.All(Markers, marker => Assert.DoesNotContain(marker, shown, StringComparison.Ordinal));
    }

    [Given(@"^la 3\.0\.0 rend requis le paramètre (\S+) de (\S+) \(changement cassant\)$")]
    public void TheProposedVersionRequiresAParameter(string parameter, string operation) => changes.Add(Breaking(operation, [parameter], "required", "query"));

    [Given(@"^aucun service n'appelle (\S+) dans le trafic de recette$")]
    public void NoServiceCalls(string operation)
    {
        traffic.Add(Called("refunds.create", ("checkout-service", 1)));
        Assert.DoesNotContain(traffic, counted => counted.Key == Keys[operation]);
    }

    [When(@"^payments-team ouvre la PR qui propose acme-payments 3\.0\.0$")]
    public async Task PaymentsTeamOpensThePullRequestThatProposes()
    {
        changes.Add(Breaking("refunds.create", ["body", "customerId"], "required"));
        await ProposedAsync(Opened);
    }

    [Then(@"^la ligne (\S+) de la page « Changements » d'acme-payments indique « aucun consommateur vu dans le trafic »$")]
    public async Task TheRowNamesNoConsumer(string operation) => Assert.Empty(Row(await PageAsync(Api), operation).Consumers);

    [Then(@"^aucun espace d'équipe ne montre d'avis qui cite (\S+)$")]
    public async Task NoTeamSpaceShowsANoticeCiting(string operation)
    {
        var shown = new List<ConsumerNoticeViewModel>();
        foreach (var team in teamSpaces.GetDirectories().Select(folder => folder.Name))
        {
            shown.AddRange((await NoticesAsync(team)).Notices);
        }

        Assert.NotEmpty(shown);
        Assert.DoesNotContain(shown.SelectMany(notice => notice.Operations), noticed => noticed.Operation == operation);
    }

    /// <summary>
    /// The pull request that proposes v3.0.0 opened at this moment: the internal view a pass of the catalogue keeps then, its
    /// comparison of v2.4.1 → v3.0.0 with the changes of the steps, the traffic kept for v2.4.1, then the step of the notices.
    /// </summary>
    private async Task ProposedAsync(DateTimeOffset at)
    {
        var repository = new RepositoryName(Forge.GitHub, "acme/payments-contracts");
        var comparison = new VersionComparison(
            new ComparisonSubject(new ApiName(Api), new ProposingPullRequest(
                new PullRequestKey(repository, new PullRequestNumber(42)),
                new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion(inForce), new ApiVersion("3.0.0")),
                    new ComparisonPrint(new OperationsPrint("print-" + inForce), new OperationsPrint("print-3.0.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(at), ChangedOperations.Of(changes))));
        var entry = new CatalogueEntry(new ServedApi(ApiIdentity.Of(Api, inForce), ApiProtocol.Rest),
            new ApiImport(ApiOwner.Of([new TeamSpaceId(Owner)]), new ImportDate(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero))));
        await catalogue.WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of([entry], []), new CataloguePass(at, VersionComparisons.Of([comparison]))),
            TestContext.Current.CancellationToken);
        operations.Keep(ApiIdentity.Of(Api, inForce), new OperationsTraffic(at, [.. traffic]));
        await NotifyAsync();
    }

    /// <summary>The step of the notices of a pass, over what the last pass of the catalogue kept.</summary>
    private Task NotifyAsync() =>
        new NotifyConsumerTeamsUseCase(catalogue, operations, Teams(), Notices())
            .HandleAsync(new NotifyConsumerTeamsCommand(PassId.New()), TestContext.Current.CancellationToken);

    private Task<ApiChangesViewModel> PageAsync(string api) =>
        new ReadApiChangesUseCase(catalogue, operations, new Foundry.UnitTest.MigrationGuides.KeptReviews(), new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiChangesQuery(new ApiName(api)), TestContext.Current.CancellationToken);

    private Task<ConsumerNoticesViewModel> NoticesAsync(string team) =>
        new ReadConsumerNoticesUseCase(Notices(), Contributor.OfTheTeam).HandleAsync(new ReadConsumerNoticesQuery(new TeamSpaceId(team)), TestContext.Current.CancellationToken);

    private TeamContextConsumerTeams Teams() => new(new TeamSpaceServices(new FileSystemTeamServices(teamSpaces.FullName)), new TeamSpaceSubscriptions(new FileSystemTeamSubscriptions(teamSpaces.FullName)));

    private FileConsumerNotices Notices() => new(decisions.FullName);

    private void Declare(string team, string service) => Write(ServicesFile(team), $"services:\n  - {service}\n");

    private string ServicesFile(string team) => Path.Combine(teamSpaces.FullName, team, ".foundry", "services.yaml");

    private static void Write(string file, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }

    /// <summary>A breaking change of this operation, as <c>diff.classifier v1</c> gives it.</summary>
    private static ChangedOperation Breaking(string operation, string[] location, string kind, string part = "request") => new(
        new OperationName(new OperationKey(Keys[operation]), new OperationId(operation)),
        new OperationChanges([new OperationChange(
            new ChangeSite(new ChangePlace(new MessagePart(part), [.. location]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(string.Empty))),
            new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")))]));

    /// <summary>The traffic of this operation the last pass kept: its calls, those of each service seen calling it.</summary>
    private static OperationTraffic Called(string operation, params (string Service, int Calls)[] callers) =>
        new(Keys[operation], callers.Sum(caller => caller.Calls), [])
        {
            Consumers = ConsumerTraffic.Of(callers.Select(caller => new ObservedCallerTraffic(caller.Service, caller.Calls))),
        };

    /// <summary>The row of this operation in the one comparison of the page.</summary>
    private static OperationChangesViewModel Row(ApiChangesViewModel changes, string operation) =>
        Assert.Single(Assert.Single(changes.Comparisons).Operations, row => row.Operation == operation);

    /// <summary>
    /// The notice holds this API, these versions, this one operation called by this one service of the team, and this date
    /// (UTC, to the minute), as the read model gives them.
    /// </summary>
    private static void AssertNotice(ConsumerNoticeViewModel notice, string api, (string Current, string Proposed) versions, (string Operation, string Service) touched, string at)
    {
        Assert.Equal((api, versions.Current, versions.Proposed), (notice.Api, notice.CurrentVersion, notice.ProposedVersion));
        Assert.Equal(DateTimeOffset.ParseExact(at, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal), notice.NoticedAt);
        var operation = Assert.Single(notice.Operations);
        Assert.Equal(touched.Operation, operation.Operation);
        Assert.Equal([touched.Service], operation.Services);
    }

    // A number of calls the steps give: 412 or 37, alone.
    [GeneratedRegex(@"(?<![\d-])(412|37)(?![\d-])")]
    private static partial Regex Calls();

    /// <summary>The internal view of the catalogue, kept in memory.</summary>
    private sealed class KeptCatalogue : ICatalogueStoreGateway
    {
        private InternalCatalogue? kept;

        public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
        {
            kept = catalogue;
            return Task.CompletedTask;
        }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(kept);
    }

    /// <summary>The traffic and the requests of the examples the last pass kept beside the operations of each API, in memory; no description kept.</summary>
    private sealed class KeptOperations : IKeptApiOperationsGateway
    {
        private readonly Dictionary<ApiIdentity, OperationsTraffic> kept = [];
        private readonly List<ImportedExampleRequest> requests = [];

        public void Keep(ApiIdentity api, OperationsTraffic traffic) => kept[api] = traffic;

        public void KeepRequest(ImportedExampleRequest request) => requests.Add(request);

        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<CatalogueOperationDescription?>(null);

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult(kept.GetValueOrDefault(api));

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([.. requests]);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
    }
}
