using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.JsonTrees;
using Foundry.Infrastructure.Microcks;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.VersionReplay;

/// <summary>
/// The rules of the replayed impact (EP-003-S05, FR-302) the scenarios do not walk through: the names a replay writes and
/// reads (Q4, Q5), the counts by prefix, never « compatible » without a replay (Q2), the test chosen by its name, the
/// staleness at the threshold, the replay kept as it was when Microcks holds no test or does not answer, and the test kept
/// in the document of the catalogue.
/// </summary>
public sealed class ReplayImpactTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 11, 10, 42, 0, TimeSpan.Zero);
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly StalenessThreshold Week = new(TimeSpan.FromDays(7));

    [Fact]
    public void A_replay_names_its_examples_its_samples_and_its_test()
    {
        Assert.Equal("ex-remboursement-01", ReplayNames.OfExample("remboursement-01"));
        Assert.Equal("trafic-12-1530-appels", ReplayNames.OfSample(12, 1530));
        Assert.Equal("rejeu-2.3.0", ReplayNames.TestOf(new ApiVersion("2.3.0")));
    }

    [Theory]
    [InlineData("trafic-1-400-appels", 400)]
    [InlineData("trafic-1-400", 400)]
    [InlineData("trafic-1", 0)]
    [InlineData("trafic-1-quatre-appels", 0)]
    [InlineData("trafic-1--400-appels", 0)]
    [InlineData("trafic-1-99999999999-appels", 99999999999)]
    [InlineData("trafic-1-99999999999999999999-appels", 0)]
    public void A_sample_represents_the_calls_its_name_carries(string name, long calls) => Assert.Equal(calls, ReplayNames.CallsOf(name));

    [Fact]
    public void Each_request_counts_by_its_prefix_and_another_name_for_nothing()
    {
        var test = ReplayTest.Of(At, [
            Step("ex-remboursement-01", passed: true),
            Step("ex-remboursement-02", passed: false),
            Step("trafic-1-400-appels", passed: false),
            Step("trafic-2-300-appels", passed: true),
            Step("trafic-3-30-appels", passed: false),
            Step("remboursement-manuel", passed: false),
        ]);

        Assert.Equal(new OperationReplay(new ReplayTally(2, 1), new SampleTally(new ReplayTally(3, 2), 430)), test.Of(Refunds));
    }

    [Fact]
    public void An_operation_of_which_the_test_replayed_no_example_nor_sample_is_not_replayed_yet()
    {
        var test = ReplayTest.Of(At, [Step("remboursement-manuel", passed: true)]);

        Assert.Null(test.Of(Refunds));
        Assert.Empty(test.Operations);
        Assert.False(OperationReplay.None.ReplayedAny());
        Assert.True(OperationReplay.None.Counting("trafic-1-1-appels", passed: true).ReplayedAny());
        Assert.True(OperationReplay.None.Counting("ex-1", passed: true).ReplayedAny());
    }

    [Fact]
    public void A_test_older_than_the_threshold_strictly_is_stale()
    {
        var test = ReplayTest.Of(At, [Step("ex-remboursement-01", passed: true)]);

        Assert.False(test.IsStaleAt(At.AddDays(7), Week));
        Assert.True(test.IsStaleAt(At.AddDays(7).AddTicks(1), Week));
    }

    [Fact]
    public async Task The_page_is_stale_once_a_replay_test_shown_is_older_than_the_threshold()
    {
        var replay = Replay().TestedBy(ReplayTest.Of(At, [Step("ex-remboursement-01", passed: false)]));

        var fresh = await Page(replay, At.AddDays(7));
        var stale = await Page(replay, At.AddDays(8));

        Assert.False(fresh.Stale);
        Assert.True(stale.Stale);
        Assert.False((await Page(Replay(), At.AddDays(30))).Stale);
        Assert.Equal(At, Assert.Single(stale.Comparisons).Replay?.TestedAt);
        Assert.Equal(new ReplayedImpactViewModel(1, 1, 0, 0, 0), Assert.Single(Assert.Single(stale.Comparisons).Operations).Replayed);
    }

    [Fact]
    public async Task Before_any_replay_test_nothing_is_replayed_on_the_page()
    {
        var page = await Page(Replay(), At);

        Assert.Null(Assert.Single(page.Comparisons).Replay?.TestedAt);
        Assert.Null(Assert.Single(Assert.Single(page.Comparisons).Operations).Replayed);
    }

    [Fact]
    public async Task The_test_of_the_replay_is_read_by_its_name_after_the_version_in_force_and_kept()
    {
        var store = new Store(Catalogue(Replay()));
        var microcks = new Tests(new MicrocksReplayTest(At, [new MicrocksReplayStep("POST /refunds", "ex-remboursement-01", false)]));

        await Project(store, microcks);

        Assert.Equal((ApiIdentity.Of("acme-payments", "3.0.0"), "rejeu-2.3.0"), Assert.Single(microcks.Asked));
        Assert.Equal(new OperationReplay(new ReplayTally(1, 1), SampleTally.None), Assert.Single(store.Read.Replays).Test?.Of(Refunds));
        Assert.Equal(1, store.Writes);
    }

    [Fact]
    public async Task The_same_test_read_again_writes_nothing()
    {
        var test = new MicrocksReplayTest(At, [new MicrocksReplayStep("POST /refunds", "ex-remboursement-01", true)]);
        var store = new Store(Catalogue(Replay().TestedBy(ReplayTest.Of(At, [Step("ex-remboursement-01", passed: true)]))));

        await Project(store, new Tests(test));

        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public async Task A_Microcks_holding_no_test_or_not_answering_leaves_the_replay_as_it_was()
    {
        var tested = Replay().TestedBy(ReplayTest.Of(At, [Step("ex-remboursement-01", passed: true)]));
        var store = new Store(Catalogue(tested));

        await Project(store, new Tests(null));
        await Project(store, new Tests(null) { Unavailable = true });

        Assert.Equal(0, store.Writes);
        Assert.Equal(tested, Assert.Single(store.Read.Replays));
    }

    [Fact]
    public async Task Before_the_first_pass_nothing_is_read_nor_written()
    {
        var store = new Store(null);
        var microcks = new Tests(null);

        await Project(store, microcks);

        Assert.Empty(microcks.Asked);
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public void The_test_of_a_replay_is_named_after_the_version_in_force_its_examples_come_from_even_once_the_version_replayed_is_in_force()
    {
        var inForce = Comparison() with
        {
            Outcome = Comparison().Outcome with
            {
                Basis = Comparison().Outcome.Basis with { Versions = new ComparedVersions(new ApiVersion("3.0.0"), new ApiVersion("3.0.0")) },
            },
        };
        var catalogue = InternalCatalogue.Of(CatalogueEntries.Of([], []), new CataloguePass(At, VersionComparisons.Of([inForce])))
            .WithReplays(VersionReplays.Of([Replay()]));

        Assert.Equal(["rejeu-2.3.0"], catalogue.ReplaysUnderTest().Select(underTest => underTest.Test));
    }

    [Fact]
    public void A_replay_kept_before_its_version_in_force_was_takes_the_one_its_comparison_compared_and_reads_no_test_without_it()
    {
        var document = StoredCatalogue.TextOf(Catalogue(Replay())).Replace(",\"inForce\":\"2.3.0\"", "", StringComparison.Ordinal);
        var orphan = StoredCatalogue.TextOf(InternalCatalogue.Of(CatalogueEntries.Of([], []), new CataloguePass(At, VersionComparisons.Of([])))
            .WithReplays(VersionReplays.Of([Replay()]))).Replace(",\"inForce\":\"2.3.0\"", "", StringComparison.Ordinal);

        Assert.DoesNotContain("inForce", document, StringComparison.Ordinal);
        Assert.Equal(["rejeu-2.3.0"], StoredCatalogue.CatalogueOf(document)!.ReplaysUnderTest().Select(underTest => underTest.Test));
        Assert.Single(StoredCatalogue.CatalogueOf(orphan)!.Replays);
        Assert.Empty(StoredCatalogue.CatalogueOf(orphan)!.ReplaysUnderTest());
    }

    [Fact]
    public async Task An_operation_the_test_did_not_replay_is_not_replayed_yet_on_the_page()
    {
        var other = new ExampleOfOperation(new OperationKey("GET /refunds/{refundId}"), "ex-consultation-01");
        var page = await Page(Replay().TestedBy(ReplayTest.Of(At, [new ReplayStep(other, ReplayOutcome.Passed)])), At);

        Assert.Equal(At, Assert.Single(page.Comparisons).Replay?.TestedAt);
        Assert.Null(Assert.Single(Assert.Single(page.Comparisons).Operations).Replayed);
    }

    [Fact]
    public void A_comparison_without_replay_has_no_test_to_read()
    {
        var catalogue = InternalCatalogue.Of(CatalogueEntries.Of([], []), new CataloguePass(At, VersionComparisons.Of([Comparison()])));

        Assert.Empty(catalogue.ReplaysUnderTest());
    }

    [Fact]
    public void The_most_recent_finished_test_of_the_name_is_read_counts_and_names_only()
    {
        var tests = JsonTree.Read("""
            [
              {"testDate": 1797000000000, "inProgress": false, "operationsHeaders": {"globals": [{"name": "x-foundry-test-name", "values": ["rejeu-2.3.0"]}]},
               "testCaseResults": [{"operationName": "POST /refunds", "testStepResults": [{"requestName": "ex-a", "success": true}, {"requestName": "", "success": false}]}]},
              {"testDate": 1797000500000, "inProgress": true, "operationsHeaders": {"globals": [{"name": "X-Foundry-Test-Name", "values": ["rejeu-2.3.0"]}]}, "testCaseResults": []},
              {"testDate": 1797000600000, "inProgress": false, "operationsHeaders": {"globals": [{"name": "X-Foundry-Test-Name", "values": ["rejeu-2.2.0"]}]}, "testCaseResults": []},
              {"testDate": 1797000700000, "inProgress": false, "operationsHeaders": {"globals": [{"name": "X-Other", "values": ["rejeu-2.3.0"]}]}, "testCaseResults": []},
              {"testDate": 1797000800000, "inProgress": false, "testCaseResults": []},
              {"testDate": 1796000000000, "operationsHeaders": {"globals": [{"name": "X-Foundry-Test-Name", "values": ["rejeu-2.3.0"]}]}, "testCaseResults": []},
              {"operationsHeaders": {"globals": [{"name": "X-Foundry-Test-Name", "values": ["rejeu-2.3.0"]}]}, "testCaseResults": []}
            ]
            """);

        var last = MicrocksReplayTests.LastNamed(tests, "rejeu-2.3.0");

        Assert.NotNull(last);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1797000000000), last.LaunchedAt);
        Assert.Equal([new MicrocksReplayStep("POST /refunds", "ex-a", true)], last.Steps);
        Assert.Null(MicrocksReplayTests.LastNamed(tests, "rejeu-1.0.0"));
    }

    [Fact]
    public async Task Without_a_Microcks_to_read_no_test_is_read()
    {
        Assert.Null(await new MicrocksReplayTests(null).LastAsync(ApiIdentity.Of("acme-payments", "3.0.0"), "rejeu-2.3.0", TestContext.Current.CancellationToken));
    }

    [Fact]
    public void The_replay_test_is_kept_in_the_document_of_the_catalogue()
    {
        var tested = Replay().TestedBy(ReplayTest.Of(At, [Step("ex-remboursement-01", passed: false), Step("trafic-1-400-appels", passed: false)]));
        var catalogue = Catalogue(tested);

        var read = StoredCatalogue.CatalogueOf(StoredCatalogue.TextOf(catalogue));

        Assert.Equal(tested, Assert.Single(read!.Replays));
        Assert.Null(Assert.Single(StoredCatalogue.CatalogueOf(StoredCatalogue.TextOf(Catalogue(Replay())))!.Replays).Test);
    }

    private static ReplayStep Step(string name, bool passed) =>
        new(new ExampleOfOperation(Refunds, name), passed ? ReplayOutcome.Passed : ReplayOutcome.Failed);

    private static VersionComparison Comparison() => new(
        new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.3.0"), new ApiVersion("3.0.0")),
                new ComparisonPrint(new OperationsPrint("print-2.3.0"), new OperationsPrint("print-3.0.0"))),
            new ComparisonFindings(ComparisonState.ProposedAt(At.AddDays(-2)), ChangedOperations.Of([
                new ChangedOperation(new OperationName(Refunds, new OperationId("refunds.create")), new OperationChanges([new OperationChange(
                    new ChangeSite(new ChangePlace(new MessagePart("request"), ["body", "reason"]), new ChangeFacet(new ChangeKind("required"), new ChangeValue(""))),
                    new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")))])),
            ]))));

    private static Foundry.Domain.Catalogue.VersionReplay Replay() => Foundry.Domain.Catalogue.VersionReplay.Opened(Comparison(),
        new ReplayOpening(new Uri("https://github.com/acme/payments-contracts/pull/43"), At.AddDays(-1)),
        new ReplaySelection([new ExampleOfOperation(Refunds, "ex-remboursement-01")], 0));

    private static InternalCatalogue Catalogue(Foundry.Domain.Catalogue.VersionReplay replay) =>
        InternalCatalogue.Of(CatalogueEntries.Of([], []), new CataloguePass(At, VersionComparisons.Of([Comparison()]))).WithReplays(VersionReplays.Of([replay]));

    private static Task<ApiChangesViewModel> Page(Foundry.Domain.Catalogue.VersionReplay replay, DateTimeOffset now)
    {
        var catalogue = InternalCatalogue.Of(CatalogueEntries.Of([], []), new CataloguePass(now, VersionComparisons.Of([Comparison()])))
            .WithReplays(VersionReplays.Of([replay]));
        return new ReadApiChangesUseCase(new Store(catalogue), new Foundry.UnitTest.Catalogue.NoKeptOperations(), new Foundry.UnitTest.MigrationGuides.KeptReviews(), new CatalogueFreshness(Week, new Clock(now)), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiChangesQuery(new ApiName("acme-payments")), TestContext.Current.CancellationToken);
    }

    private static Task Project(Store store, Tests microcks) =>
        new ProjectReplayTestsUseCase(store, microcks).HandleAsync(new ProjectReplayTestsCommand(PassId.New()), TestContext.Current.CancellationToken);

    private sealed class Store(InternalCatalogue? kept) : ICatalogueStoreGateway, IKeptCatalogueGateway
    {
        public InternalCatalogue Read => kept!;

        public int Writes { get; private set; }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(kept);

        public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
        {
            kept = catalogue;
            Writes++;
            return Task.CompletedTask;
        }
    }

    private sealed class Tests(MicrocksReplayTest? test) : IReplayTestsGateway
    {
        public List<(ApiIdentity, string)> Asked { get; } = [];

        public bool Unavailable { get; init; }

        public ValueTask<MicrocksReplayTest?> LastAsync(ApiIdentity replayed, string name, CancellationToken cancellationToken)
        {
            Asked.Add((replayed, name));
            return Unavailable
                ? throw new CatalogueMicrocksUnavailableException()
                : ValueTask.FromResult(test);
        }
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
