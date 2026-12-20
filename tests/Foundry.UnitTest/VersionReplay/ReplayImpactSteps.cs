// Bindings of replay-impact.feature: what the replay test the team's CI launched in Microcks against the mock of the new
// version breaks, at the use-case level (EP-003-S05, FR-302, NFR-02, NFR-03). The internal view of the catalogue holds the
// comparison acme-payments v2.3.0 → v3.0.0 of the pull request n°42 of acme/payments-contracts, changing refunds.create
// (POST /refunds) and refunds.get (GET /refunds/{refundId}), and the replay pull request of v3.0.0 opened on 2026-12-10.
// Each pass runs ProjectReplayTestsUseCase: Microcks answers the page of tests of tests/Resources/reference/replay-impact/
// acme-payments-3.0.0-tests.json, read by the real reader of the adapter (MicrocksReplayTests.LastNamed): the test
// « rejeu-2.3.0 » launched on 2026-12-11 at 10:42, beside a more recent test of no name, one still running and an older
// one. Inès reads the « Changements » page (ReadApiChangesUseCase); the column « Impact rejoué » is written here from the
// counts of the page, in the words of the page. The dates are read in UTC.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;
using Foundry.Infrastructure.Microcks;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.VersionReplay;

[Binding]
[Scope(Tag = "replay-impact")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ReplayImpactSteps
{
    private const string Api = "acme-payments";
    private const string Refunds = "POST /refunds";
    private const string RefundsGet = "GET /refunds/{refundId}";
    private const string TestsFile = "acme-payments-3.0.0-tests.json";
    private const string Pay = "pay_31Fz9c";
    private const string SyntheticIban = "FR7630006000011234567890189";

    private static readonly ApiIdentity Replayed = ApiIdentity.Of(Api, "3.0.0");

    private readonly KeptCatalogue store = new();
    private readonly ReferenceTests microcks = new();
    private readonly SetClock clock = new();
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private DateTimeOffset readingDay = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
    private VersionComparison? comparison;
    private DateTimeOffset replayOpenedAt;
    private ApiChangesViewModel? page;

    [Given(@"^acme-payments v2\.3\.0 en vigueur chez payments-team, et la PR n°(\d+) du dépôt « (\S+) » qui propose acme-payments v3\.0\.0, qui change refunds\.create et refunds\.get$")]
    public void TheProposedVersion(int number, string repository)
    {
        var name = new RepositoryName(Forge.GitHub, repository);
        comparison = new VersionComparison(
            new ComparisonSubject(new ApiName(Api), new ProposingPullRequest(
                new PullRequestKey(name, new PullRequestNumber(number)),
                new PullRequestHead(new Uri($"https://github.com/{repository}/pull/{number}"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion("2.3.0"), new ApiVersion("3.0.0")),
                    new ComparisonPrint(new OperationsPrint("print-2.3.0"), new OperationsPrint("print-3.0.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(new DateTimeOffset(2026, 12, 9, 9, 50, 0, TimeSpan.Zero)), ChangedOperations.Of([
                    Changed(Refunds, "refunds.create"),
                    Changed(RefundsGet, "refunds.get"),
                ]))));
    }

    [Given(@"^la PR de rejeu de la v3\.0\.0 ouverte le (\d{4}-\d{2}-\d{2})$")]
    public void TheReplayPullRequestOpened(string day) => replayOpenedAt = Day(day).AddHours(9).AddMinutes(15);

    [Given(@"^le seuil d'ancienneté est de (\d+) jours$")]
    public void TheStalenessThreshold(int days) => threshold = new StalenessThreshold(TimeSpan.FromDays(days));

    [Given(@"^un test Microcks lancé par la CI de payments-team le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}) contre le mock d'acme-payments v3\.0\.0, où (\d+) des (\d+) exemples de refunds\.create échouent$")]
    public void ATestWhereExamplesFail(string day, string time, int failing, int replayed)
    {
        Assert.Equal(Day(day) + TimeSpan.Parse(time, CultureInfo.InvariantCulture), microcks.ReadTestLaunchedAt());
        Assert.Equal((replayed, failing), microcks.ReadTestCounts(Refunds, "ex-"));
    }

    [Given(@"^un test Microcks où (\d+) des (\d+) échantillons de trafic de refunds\.create, représentant ([\d ]+) appels, sont refusés par le mock v3\.0\.0$")]
    public void ATestWhereSamplesAreRefused(int refused, int replayed, string calls)
    {
        Assert.Equal((replayed, refused), microcks.ReadTestCounts(Refunds, "trafic-"));
        Assert.Equal(Count(calls), microcks.ReadTestRefusedCalls(Refunds));
    }

    [Given(@"^un test Microcks où les (\d+) exemples et les (\d+) échantillons de trafic de refunds\.get réussissent$")]
    public void ATestWhereEverythingPasses(int examples, int samples)
    {
        Assert.Equal((examples, 0), microcks.ReadTestCounts(RefundsGet, "ex-"));
        Assert.Equal((samples, 0), microcks.ReadTestCounts(RefundsGet, "trafic-"));
    }

    [Given(@"^un rejeu dont un exemple qui échoue porte pay_31Fz9c et un échantillon refusé porte une valeur synthétique d'IBAN$")]
    public void AReplayCarryingValues()
    {
        Assert.Contains(Pay, microcks.Text, StringComparison.Ordinal);
        Assert.Contains(SyntheticIban, microcks.Text, StringComparison.Ordinal);
    }

    [Given(@"^le seuil d'ancienneté est de (\d+) jours et le dernier test Microcks date du (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void TheThresholdAndTheLastTest(int days, string day, string time)
    {
        threshold = new StalenessThreshold(TimeSpan.FromDays(days));
        Assert.Equal(Day(day) + TimeSpan.Parse(time, CultureInfo.InvariantCulture), microcks.ReadTestLaunchedAt());
    }

    [When(@"^Inès ouvre la page « Changements » d'acme-payments$")]
    public async Task InesOpensTheChangesPage() => page = await PassThenPageAsync();

    [When(@"^Inès ouvre la page « Changements » d'acme-payments le (\d{4}-\d{2}-\d{2})$")]
    public async Task InesOpensTheChangesPageThatDay(string day)
    {
        readingDay = Day(day);
        page = await PassThenPageAsync();
    }

    [Then(@"^la colonne « Impact rejoué » de refunds\.create montre « (.+) »$")]
    public void TheColumnOfRefundsCreateShows(string shown) => Assert.Contains(shown, ImpactParts(Refunds));

    [Then(@"^le résultat porte la date du test, (\d{4}-\d{2}-\d{2} \d{2}:\d{2})$")]
    public void TheResultIsDated(string at) => Assert.Equal(at, TestedAt());

    [Then(@"^la colonne « Impact rejoué » de refunds\.get montre « (.+) », daté du test$")]
    public void TheColumnOfRefundsGetShows(string shown)
    {
        Assert.Equal([shown], ImpactParts(RefundsGet));
        Assert.Equal("2026-12-11 10:42", TestedAt());
    }

    [Then(@"^la page ne montre que des comptes$")]
    public void ThePageShowsCountsOnly()
    {
        var impact = OperationOf(Refunds).Replayed;
        Assert.NotNull(impact);
        Assert.Equal(new ReplayedImpactViewModel(61, 17, 12, 4, 1530), impact);
    }

    [Then(@"^ni pay_31Fz9c ni aucune valeur d'échantillon de trafic n'apparaît$")]
    public void NoValueShows()
    {
        var json = JsonSerializer.Serialize(page);
        var kept = store.Written;
        foreach (var value in new[] { Pay, SyntheticIban, "amount is required", "does not match" })
        {
            Assert.DoesNotContain(value, json, StringComparison.Ordinal);
            Assert.DoesNotContain(value, kept, StringComparison.Ordinal);
        }

        // The page names no request either: neither an example nor a sample of the test.
        Assert.DoesNotContain("remboursement-", json, StringComparison.Ordinal);
        Assert.DoesNotContain("trafic-", json, StringComparison.Ordinal);
        Assert.Contains("1530", kept.Replace(" ", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Then(@"^la colonne garde « (.+) · (\d{4}-\d{2}-\d{2} \d{2}:\d{2}) »$")]
    public void TheColumnKeeps(string shown, string at)
    {
        Assert.Contains(shown, ImpactParts(Refunds));
        Assert.Equal(at, TestedAt());
    }

    [Then(@"^la page est signalée « ancienne »$")]
    public void ThePageIsStale()
    {
        Assert.True(page!.Stale);
        Assert.False(store.Kept!.VerificationAt(clock.Now).IsStaleUnder(threshold));
    }

    /// <summary>
    /// The pass of the reading day, at 06:00: the internal view of the catalogue with the comparison and the replay of v3.0.0,
    /// then the replay test read in Microcks; then the page, at 09:00.
    /// </summary>
    private async Task<ApiChangesViewModel> PassThenPageAsync()
    {
        var pass = readingDay.AddHours(6);
        var replay = Foundry.Domain.Catalogue.VersionReplay.Opened(comparison!, new ReplayOpening(new Uri("https://github.com/acme/payments-contracts/pull/43"), replayOpenedAt),
            new ReplaySelection([new ExampleOfOperation(new OperationKey(Refunds), "ex-remboursement-01")], 0));
        var catalogue = InternalCatalogue.Of(CatalogueEntries.Of([], []), new CataloguePass(pass, VersionComparisons.Of([comparison!])))
            .WithReplays(VersionReplays.Of([replay]));
        await store.WriteAsync(catalogue, TestContext.Current.CancellationToken);
        clock.Now = pass;
        await new ProjectReplayTestsUseCase(store, microcks).HandleAsync(new ProjectReplayTestsCommand(PassId.New()), TestContext.Current.CancellationToken);
        clock.Now = readingDay.AddHours(9);
        return await new ReadApiChangesUseCase(store, new Foundry.UnitTest.Catalogue.NoKeptOperations(), new Foundry.UnitTest.MigrationGuides.KeptReviews(), new CatalogueFreshness(threshold, clock), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiChangesQuery(new ApiName(Api)), TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The column « Impact rejoué » of an operation, as the page writes it from its counts, before its date: « 17 exemples sur 61
    /// échouent », « 4 échantillons de trafic sur 12 refusés (400), représentant 1 530 appels », or « compatible »; none
    /// while no test replayed it.
    /// </summary>
    private List<string> ImpactParts(string key)
    {
        if (OperationOf(key).Replayed is not { } impact)
        {
            return [];
        }

        var parts = new List<string>();
        if (impact.FailedExamples > 0)
        {
            parts.Add($"{impact.FailedExamples} exemples sur {impact.Examples} échouent");
        }

        if (impact.RefusedSamples > 0)
        {
            parts.Add($"{impact.RefusedSamples} échantillons de trafic sur {impact.Samples} refusés (400), représentant {Grouped(impact.RefusedCalls)} appels");
        }

        return parts.Count > 0 || impact.Examples + impact.Samples == 0 ? parts : ["compatible"];
    }

    private string? TestedAt() => Assert.Single(page!.Comparisons).Replay?.TestedAt?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private OperationChangesViewModel OperationOf(string key) =>
        Assert.Single(Assert.Single(page!.Comparisons).Operations, operation => operation.Key == key);

    private static string Grouped(long count) => count.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');

    private static int Count(string written) => int.Parse(written.Replace(" ", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);

    private static DateTimeOffset Day(string day) =>
        DateTimeOffset.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    private static ChangedOperation Changed(string key, string id) => new(
        new OperationName(new OperationKey(key), new OperationId(id)),
        new OperationChanges([new OperationChange(
            new ChangeSite(new ChangePlace(new MessagePart("request"), ["body", "reason"]), new ChangeFacet(new ChangeKind("required"), new ChangeValue(""))),
            new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")))]));

    /// <summary>The internal view of the catalogue, kept in memory, and what was last written of it, as JSON.</summary>
    private sealed class KeptCatalogue : ICatalogueStoreGateway, IKeptCatalogueGateway
    {
        public InternalCatalogue? Kept { get; private set; }

        public string Written { get; private set; } = string.Empty;

        public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
        {
            Kept = catalogue;
            Written = Foundry.Infrastructure.Catalogue.StoredCatalogue.TextOf(catalogue);
            return Task.CompletedTask;
        }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Kept);
    }

    /// <summary>
    /// Microcks, holding for acme-payments v3.0.0 the page of tests of the reference file, read by the real reader of the
    /// adapter; it holds no test of another version.
    /// </summary>
    private sealed class ReferenceTests : IReplayTestsGateway
    {
        public string Text { get; } = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "VersionReplay", "reference", TestsFile));

        public ValueTask<MicrocksReplayTest?> LastAsync(ApiIdentity replayed, string name, CancellationToken cancellationToken) =>
            ValueTask.FromResult(replayed == Replayed ? MicrocksReplayTests.LastNamed(JsonTree.Read(Text), name) : null);

        /// <summary>The test « rejeu-2.3.0 » of the file, read here apart from the adapter, to check the reference itself.</summary>
        private JsonElement ReadTest()
        {
            using var document = JsonDocument.Parse(Text);
            return document.RootElement.EnumerateArray().Single(test => test.GetProperty("id").GetString() == "6b26t2").Clone();
        }

        public DateTimeOffset ReadTestLaunchedAt() => DateTimeOffset.FromUnixTimeMilliseconds(ReadTest().GetProperty("testDate").GetInt64());

        public (int Replayed, int Failing) ReadTestCounts(string operation, string prefix)
        {
            var steps = Steps(operation).Where(step => step.GetProperty("requestName").GetString()!.StartsWith(prefix, StringComparison.Ordinal)).ToList();
            return (steps.Count, steps.Count(step => !step.GetProperty("success").GetBoolean()));
        }

        public long ReadTestRefusedCalls(string operation) =>
            Steps(operation)
                .Where(step => step.GetProperty("requestName").GetString()!.StartsWith("trafic-", StringComparison.Ordinal) && !step.GetProperty("success").GetBoolean())
                .Sum(step => long.Parse(step.GetProperty("requestName").GetString()!.Split('-')[2], CultureInfo.InvariantCulture));

        private JsonElement.ArrayEnumerator Steps(string operation) =>
            ReadTest().GetProperty("testCaseResults").EnumerateArray()
                .Single(result => result.GetProperty("operationName").GetString() == operation)
                .GetProperty("testStepResults").EnumerateArray();
    }

    private sealed class SetClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
