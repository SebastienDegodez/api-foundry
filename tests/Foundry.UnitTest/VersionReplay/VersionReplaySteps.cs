// Bindings of version-replay.feature: the replay of a proposed version at the use-case level (EP-003-S03, FR-302,
// NFR-03). The internal view of the catalogue holds acme-payments v2.4.1 and the examples payments-team delivered for it
// (the 64 of tests/Resources/reference/version-replay/acme-payments-2.4.1-examples.yaml, reviewed by Inès), as
// ProjectCatalogue and ProjectApiExamples keep them; the opening of the pull request that proposes v3.0.0 is the
// comparison a pass of the catalogue keeps of it. Each pass then runs PrepareVersionReplaysUseCase: Microcks is an
// in-memory double of IReplayExamplesGateway that answers the dataset for v2.4.1 and, for v3.0.0, what the steps say its
// importer imported; the forge is the real ForgeReplayPullRequests, whose deliveries are recorded instead of being opened,
// the pull requests of acme/payments-contracts and the language of payments-team answered by doubles. Inès reads the
// « Changements » page (ReadApiChangesUseCase), written here as the page writes it. The dates are read in UTC.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;
using Reqnroll;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.VersionReplay;

[Binding]
[Scope(Tag = "version-replay")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class VersionReplaySteps
{
    private const string Api = "acme-payments";
    private const string DayFormat = "yyyy-MM-dd";
    private const string Dataset = "acme-payments-2.4.1-examples.yaml";

    // The 3 examples of the dataset reviewed and delivered but not replayed yet in Microcks (the header of the dataset).
    private static readonly string[] NotReplayed = ["remboursement-31", "remboursement-32", "consultation-32"];

    private static readonly DateTimeOffset Delivered = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Replayed = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    private readonly KeptCatalogue store = new();
    private readonly MicrocksExamples microcks = new();
    private readonly RecordedForge forge = new();
    private readonly ReplayClock clock = new();
    private readonly PrepareVersionReplaysUseCase prepare;
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private RepositoryName repository = new(Forge.GitHub, "acme/payments-contracts");
    private string team = "payments-team";
    private List<ReplayableExample> dataset = [];
    private bool verified;
    private ApiChangesViewModel? page;

    public VersionReplaySteps()
    {
        prepare = new PrepareVersionReplaysUseCase(store, microcks, new ForgeReplayPullRequests(forge.OpenAsync, forge.AddressOfAsync, forge.UpdateAsync, forge, forge), new NoReplayTraffic(), clock);
    }

    [Given(@"^l'administrateur lie le dépôt « (\S+) » à (\S+), qui écrit ses PR en français$")]
    public void TheAdministratorBindsTheRepository(string bound, string boundTeam)
    {
        repository = new RepositoryName(Forge.GitHub, bound);
        team = boundTeam;
        forge.Language = "fr";
    }

    [Given(@"^acme-payments v2\.4\.1 en vigueur, importée par l'importeur du dépôt « (\S+) », avec les 64 exemples de refunds\.create et refunds\.get du jeu « (\S+) », relus par Inès et livrés$")]
    public void TheVersionInForceWithItsExamples(string bound, string file)
    {
        Assert.Equal(repository.Value, bound);
        dataset = DatasetExamples(file);
        Assert.Equal(64, dataset.Count);
        microcks.Hold(ApiIdentity.Of(Api, "2.4.1"), dataset);
    }

    [Given(@"^acme-payments v2\.4\.1 en vigueur avec 61 exemples vérifiés$")]
    [Given(@"^64 exemples en v2\.4\.1, dont 61 vérifiés et 3 relus et livrés mais pas encore rejoués dans Microcks$")]
    public void SixtyOneVerified() => verified = true;

    [When(@"^Inès ouvre le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) la PR n°(\d+) du dépôt « (\S+) » qui propose acme-payments v3\.0\.0$")]
    public async Task InesOpensThePullRequestThatProposes(string day, string time, int number, string bound)
    {
        Assert.Equal(repository.Value, bound);
        await ProposedAsync(At(day, time), number);
    }

    [Then(@"^une PR de rejeu « (.+) » est ouverte dans le dépôt « (\S+) » de (\S+)$")]
    public void AReplayPullRequestIsOpened(string title, string bound, string owner)
    {
        var delivery = Assert.Single(forge.Deliveries);
        Assert.Equal(title, delivery.Description().Title.Value);
        Assert.Equal(bound, delivery.Base().Repository.Value);
        Assert.Equal(team, owner);
    }

    [Then(@"^elle écrit les (\d+) exemples vérifiés de la v(\S+) comme exemples de la v(\S+)$")]
    public void ItWritesTheVerifiedExamplesAsExamplesOfTheNewVersion(int count, string inForce, string replayed)
    {
        var written = WrittenExamples(out var version);
        Assert.Equal(replayed, version);
        Assert.Equal(count, written.Count);
        Assert.Equal(VerifiedOf(inForce).Order(StringComparer.Ordinal), written.Order(StringComparer.Ordinal));
    }

    [Then(@"^la PR de rejeu porte les (\d+) exemples vérifiés$")]
    public void TheReplayCarriesTheVerifiedExamples(int count)
    {
        var written = WrittenExamples(out _);
        Assert.Equal(count, written.Count);
        Assert.Equal(VerifiedOf("2.4.1").Order(StringComparer.Ordinal), written.Order(StringComparer.Ordinal));
    }

    [Then(@"^les (\d+) exemples non rejoués n'y figurent pas$")]
    public void TheExamplesNotReplayedAreNotThere(int count)
    {
        Assert.Equal(count, NotReplayed.Length);
        var written = WrittenExamples(out _);
        Assert.All(NotReplayed, name => Assert.DoesNotContain(name, written));
    }

    [Given(@"^la PR de rejeu de la v3\.0\.0 ouverte le (\d{4}-\d{2}-\d{2}) avec (\d+) exemples, non fusionnée, et la page « Changements » qui montre « (.+) »$")]
    public async Task TheReplayOpenedAndThePageShows(string day, int count, string shown)
    {
        await TheReplayOpened(day, count);
        Assert.Equal(shown, ReplayLine(await PageAsync()));
    }

    [Given(@"^la PR de rejeu de la v3\.0\.0 ouverte le (\d{4}-\d{2}-\d{2}) avec (\d+) exemples$")]
    public async Task TheReplayOpened(string day, int count)
    {
        verified = true;
        await ProposedAsync(At(day, "09:15"), 42);
        Assert.Equal(count, WrittenExamples(out _).Count);
    }

    [When(@"^Inès fusionne la PR de rejeu le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void InesMergesTheReplay(string day, string time) => forge.MergedAt = At(day, time);

    [Then(@"^tant que les (\d+) exemples ne sont pas disponibles sur le mock de la v(\S+), la page « Changements » montre toujours « (.+) », y compris à (\d{2}:\d{2})$")]
    public async Task UntilAvailableThePageShowsNotImported(int count, string version, string shown, string time)
    {
        Assert.Empty(microcks.Of(ApiIdentity.Of(Api, version)));
        Assert.Equal(count, WrittenExamples(out _).Count);
        await PassAsync(At(Day(forge.MergedAt), time));
        Assert.EndsWith(shown, ReplayLine(await PageAsync()), StringComparison.Ordinal);
    }

    [Then(@"^une fois les (\d+) exemples disponibles sur le mock de la v(\S+), à (\d{2}:\d{2}), la page « Changements » montre « (.+) »$")]
    public async Task OnceAvailableThePageShowsThem(int count, string version, string time, string shown)
    {
        var imported = dataset.Where(example => !NotReplayed.Contains(example.Example))
            .Select(example => example with { Example = ReplayNames.OfExample(example.Example) }).ToList();
        Assert.Equal(count, imported.Count);
        microcks.Hold(ApiIdentity.Of(Api, version), imported);
        await PassAsync(At(Day(forge.MergedAt), time));
        Assert.Equal(shown, ImportLine(await PageAsync(), version));
    }

    [When(@"^Inès ouvre la page « Changements » d'acme-payments$")]
    public async Task InesOpensTheChangesPage() => page = await PageAsync();

    [Then(@"^la page montre « (.+) » avec l'adresse de la PR$")]
    public void ThePageShowsTheReplayWithItsAddress(string shown)
    {
        var replay = Assert.Single(page!.Comparisons).Replay;
        Assert.Equal(shown, ReplayLine(page));
        Assert.Equal(forge.Opened, replay!.Address);
    }

    [Given(@"^le seuil d'ancienneté est de (\d+) jours et la page « Changements » d'acme-payments a été vérifiée pour la dernière fois le (\d{4}-\d{2}-\d{2})$")]
    public async Task TheThresholdAndTheLastVerification(int days, string day)
    {
        threshold = new StalenessThreshold(TimeSpan.FromDays(days));
        verified = true;
        await ProposedAsync(At(day, "10:00"), 42);
    }

    [When(@"^Inès ouvre la page le (\d{4}-\d{2}-\d{2})$")]
    public async Task InesOpensThePageOn(string day)
    {
        clock.Now = At(day, "10:00");
        page = await PageAsync();
    }

    [Then(@"^elle affiche « vérifiée le (\d{4}-\d{2}-\d{2}) »$")]
    public void ItShowsItsLastVerification(string day) =>
        Assert.Equal(day, page!.VerifiedAt is { } at ? Day(at) : null);

    [Then(@"^elle est signalée « ancienne »$")]
    public void ItIsStale() => Assert.True(page!.Stale, "the page verified more than the threshold ago is not stale");

    /// <summary>
    /// The pull request that proposes v3.0.0 opened at this moment: the internal view a pass of the catalogue keeps then, its
    /// comparison of v2.4.1 → v3.0.0 and the examples of v2.4.1 with their last test, then the replay step of that pass.
    /// </summary>
    private async Task ProposedAsync(DateTimeOffset at, int number)
    {
        var comparison = new VersionComparison(
            new ComparisonSubject(new ApiName(Api), new ProposingPullRequest(
                new PullRequestKey(repository, new PullRequestNumber(number)),
                new PullRequestHead(new Uri($"https://github.com/{repository.Value}/pull/{number}"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                    new ComparisonPrint(new OperationsPrint("print-2.4.1"), new OperationsPrint("print-3.0.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(at), ChangedOperations.Of([]))));
        forge.Proposing = new OpenPullRequest(number, comparison.Subject.PullRequest.Head.Address, "a1b2c3d", "main");
        var entry = new CatalogueEntry(new ServedApi(ApiIdentity.Of(Api, "2.4.1"), ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero))))
            .ExaminedAs(ApiExamples.Of(dataset.Select(Delivery)));
        await store.WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of([entry], []), new CataloguePass(at, VersionComparisons.Of([comparison]))),
            TestContext.Current.CancellationToken);
        await PassAsync(at);
    }

    private async Task PassAsync(DateTimeOffset at)
    {
        clock.Now = at;
        await prepare.HandleAsync(new PrepareVersionReplaysCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    private Task<ApiChangesViewModel> PageAsync() =>
        new ReadApiChangesUseCase(store, new Foundry.UnitTest.Catalogue.NoKeptOperations(), new Foundry.UnitTest.MigrationGuides.KeptReviews(), new CatalogueFreshness(threshold, clock), SignedInUser.MemberOf()).HandleAsync(new ReadApiChangesQuery(new ApiName(Api)), TestContext.Current.CancellationToken);

    /// <summary>An example of the dataset as the internal view keeps it: reviewed by Inès, merged, replayed with success unless it is one of the 3 not replayed.</summary>
    private DeliveredApiExample Delivery(ReplayableExample example) => new(
        example.ExampleOf(),
        new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", example.Response.Status), new ValueList<string>(["dictionary"])),
            new ExampleProof(
                new ExampleEndorsement(new ExampleReviewer("Inès", Delivered), Delivered),
                verified && !NotReplayed.Contains(example.Example) ? new ExampleReplay(ReplayOutcome.Passed, Replayed) : null)));

    /// <summary>The names of the examples of this version that are verified, as the dataset and the steps say.</summary>
    private List<string> VerifiedOf(string version)
    {
        Assert.Equal("2.4.1", version);
        return [.. dataset.Select(example => example.Example).Where(name => !NotReplayed.Contains(name)).Select(ReplayNames.OfExample)];
    }

    /// <summary>The examples the one replay pull request writes, by name, and the version its APIExamples file names.</summary>
    private List<string> WrittenExamples(out string version)
    {
        var delivery = Assert.Single(forge.Deliveries);
        var file = Assert.Single(delivery.Files());
        var yaml = new YamlStream();
        yaml.Load(new StringReader(file.Content));
        var root = (YamlMappingNode)yaml.Documents[0].RootNode;
        Assert.Equal("APIExamples", ((YamlScalarNode)root["kind"]).Value);
        var metadata = (YamlMappingNode)root["metadata"];
        Assert.Equal(Api, ((YamlScalarNode)metadata["name"]).Value);
        version = ((YamlScalarNode)metadata["version"]).Value!;
        return [.. ((YamlMappingNode)root["operations"]).Children.Values.Cast<YamlMappingNode>()
            .SelectMany(operation => operation.Children.Keys.Cast<YamlScalarNode>().Select(name => name.Value!))];
    }

    /// <summary>« PR de rejeu ouverte le 2026-12-10 · 61 exemples, pas encore importés », as the page writes the replay of its one comparison.</summary>
    private static string ReplayLine(ApiChangesViewModel changes)
    {
        var replay = Assert.Single(changes.Comparisons).Replay;
        Assert.NotNull(replay);
        var examples = replay.ImportedAt is null ? $"{replay.Examples} exemples, pas encore importés" : $"{replay.Examples} exemples importés";
        return $"PR de rejeu ouverte le {Day(replay.OpenedAt)} · {examples}";
    }

    /// <summary>« 61 exemples disponibles sur le mock de la v3.0.0 depuis le 2026-12-10 à 11:20 », once imported.</summary>
    private static string ImportLine(ApiChangesViewModel changes, string version)
    {
        var replay = Assert.Single(changes.Comparisons).Replay;
        Assert.NotNull(replay);
        Assert.NotNull(replay.ImportedAt);
        var at = replay.ImportedAt.Value;
        return $"{replay.Examples} exemples disponibles sur le mock de la v{version} depuis le {Day(at)} à {at.ToString("HH:mm", CultureInfo.InvariantCulture)}";
    }

    private static string Day(DateTimeOffset at) => at.ToString(DayFormat, CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>The examples of the dataset, as Microcks holds them: operation, name, request and response.</summary>
    internal static List<ReplayableExample> DatasetExamples(string file)
    {
        var yaml = new YamlStream();
        yaml.Load(new StringReader(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "VersionReplay", "reference", file))));
        var operations = (YamlMappingNode)((YamlMappingNode)yaml.Documents[0].RootNode)["operations"];
        return [.. operations.Children.SelectMany(operation => ((YamlMappingNode)operation.Value).Children.Select(example =>
            Replayable(((YamlScalarNode)operation.Key).Value!, ((YamlScalarNode)example.Key).Value!, (YamlMappingNode)example.Value)))];
    }

    private static ReplayableExample Replayable(string operation, string name, YamlMappingNode example)
    {
        var request = (YamlMappingNode)example["request"];
        var response = (YamlMappingNode)example["response"];
        return new ReplayableExample(operation, name,
            new ReplayedRequest(Pairs(request, "parameters"), Pairs(request, "headers"), Json(request, "body")),
            new ReplayedResponse(((YamlScalarNode)response["status"]).Value!, ((YamlScalarNode)response["mediaType"]).Value!, [], Json(response, "body")));
    }

    private static List<KeyValuePair<string, string>> Pairs(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out var found)
            ? [.. ((YamlMappingNode)found).Children.Select(pair => KeyValuePair.Create(((YamlScalarNode)pair.Key).Value!, ((YamlScalarNode)pair.Value).Value!))]
            : [];

    private static string Json(YamlMappingNode node, string key) =>
        node.Children.TryGetValue(new YamlScalarNode(key), out var found) ? JsonOf(found)!.ToJsonString() : string.Empty;

    private static JsonNode? JsonOf(YamlNode node) => node switch
    {
        YamlMappingNode mapping => new JsonObject(mapping.Children.Select(pair => KeyValuePair.Create(((YamlScalarNode)pair.Key).Value!, JsonOf(pair.Value)))),
        YamlSequenceNode sequence => new JsonArray([.. sequence.Children.Select(JsonOf)]),
        YamlScalarNode { Value: var text } when long.TryParse(text, CultureInfo.InvariantCulture, out var number) => JsonValue.Create(number),
        YamlScalarNode scalar => JsonValue.Create(scalar.Value),
        _ => null,
    };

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

    /// <summary>Microcks, as the replay reads it: the examples it holds of each version, none for a version it does not hold.</summary>
    private sealed class MicrocksExamples : IReplayExamplesGateway
    {
        private readonly Dictionary<ApiIdentity, IReadOnlyList<ReplayableExample>> held = [];

        public void Hold(ApiIdentity api, IReadOnlyList<ReplayableExample> examples) => held[api] = examples;

        public IReadOnlyList<ReplayableExample> Of(ApiIdentity api) => held.GetValueOrDefault(api) ?? [];

        public ValueTask<IReadOnlyList<ReplayableExample>> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(Of(api));
    }

    /// <summary>
    /// The forge of acme/payments-contracts: the pull request that proposes the version, open on it, and every delivery handed
    /// to it recorded instead of opened, the replay then found from its branch; the language of the pull requests of the team.
    /// </summary>
    private sealed class RecordedForge : IRepositoryPullRequestsGateway, ITeamSpaceSettings
    {
        private readonly Dictionary<BranchName, Uri> branches = [];

        public List<Domain.Proposal.PullRequestDelivery> Deliveries { get; } = [];

        public OpenPullRequest? Proposing { get; set; }

        public Uri? Opened { get; private set; }

        public string Language { get; set; } = "en";

        public DateTimeOffset MergedAt { get; set; }

        public ValueTask<Uri> OpenAsync(Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            Deliveries.Add(delivery);
            Opened = new Uri($"https://github.com/{delivery.Base().Repository.Value}/pull/{100 + Deliveries.Count}");
            branches[delivery.Branch()] = Opened;
            return ValueTask.FromResult(Opened);
        }

        public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult(branches.GetValueOrDefault(head));

        public ValueTask<Uri?> UpdateAsync(Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            throw new NotSupportedException("No scenario proposes a version again.");

        public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<OpenPullRequest>>(Proposing is { } open ? [open] : []);

        public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<PullRequestContract>>([]);

        public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
            ValueTask.FromResult<PullRequestOutcome?>(null);

        public ValueTask<string> PullRequestLanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Language);

        public ValueTask<GenerationSettings> GenerationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<GenerationSettings?> GenerationIfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<AiChoice> AiChoiceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<DisabledAlgorithms> DisabledAlgorithmsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class ReplayClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 10, 9, 15, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
