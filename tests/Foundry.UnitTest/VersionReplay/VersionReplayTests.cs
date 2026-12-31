using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.VersionReplay;

/// <summary>
/// The rules of the replay of a proposed version (EP-003-S03, FR-302) the scenarios do not walk through: the verified
/// examples of an operation the new version removes left out and counted (Q1), a replay opened once per version and its pull
/// request rewritten when the version is proposed again before its merge (Q2), its examples imported only once all held, a
/// replay kept as long as its comparison, the replays kept in the document of the catalogue, and the replay pull request as
/// the forge receives it, opened or rewritten.
/// </summary>
public sealed class VersionReplayTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 10, 9, 15, 0, TimeSpan.Zero);
    private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/payments-contracts");
    private static readonly ExampleOfOperation Refund = new(new OperationKey("POST /refunds"), "remboursement-01");
    private static readonly ExampleOfOperation Lookup = new(new OperationKey("GET /refunds/{refundId}"), "consultation-01");

    [Fact]
    public void The_verified_examples_of_an_operation_the_new_version_removes_are_left_out_and_counted()
    {
        var selection = ReplaySelection.Of(Examples(verified: [Refund, Lookup]), new HashSet<OperationKey> { Lookup.Operation });

        Assert.Equal([Refund], selection.Examples);
        Assert.Equal(1, selection.Withdrawn);
    }

    [Fact]
    public void Only_the_verified_examples_are_selected()
    {
        var selection = ReplaySelection.Of(Examples(verified: [Refund], notReplayed: [Lookup]), new HashSet<OperationKey>());

        Assert.Equal([Refund], selection.Examples);
        Assert.Equal(0, selection.Withdrawn);
    }

    [Fact]
    public void A_comparison_counts_as_removed_the_operations_its_version_removes()
    {
        var comparison = Comparison(ChangedOperations.Of([
            Changed("GET /refunds/{refundId}", Change("operation", "removed")),
            Changed("POST /refunds", Change("property", "removed")),
            new ChangedOperation(new OperationName(new OperationKey("DELETE /refunds/{refundId}"), null),
                new OperationChanges([Change("property", "removed"), Change("operation", "removed")])),
        ]));

        Assert.Equal(new HashSet<OperationKey> { Lookup.Operation, new("DELETE /refunds/{refundId}") }, comparison.RemovedOperations());
    }

    [Fact]
    public void Replays_holding_the_same_replays_are_the_same_whatever_was_handled_again()
    {
        var opened = Opened(Comparison(ChangedOperations.Of([])));
        var kept = VersionReplays.Of([opened]);

        Assert.True(kept.With(opened with { }).HoldTheSame(kept));
        Assert.False(kept.With(opened.ImportCheckedAgainst([Written(Refund), Written(Lookup)], At.AddHours(1))).HoldTheSame(kept));
        Assert.False(VersionReplays.None.HoldTheSame(kept));
    }

    [Fact]
    public void A_replay_is_imported_once_Microcks_holds_all_its_examples_and_is_never_dated_again()
    {
        var opened = Opened(Comparison(ChangedOperations.Of([])));

        var partly = opened.ImportCheckedAgainst([Written(Refund)], At.AddHours(1));
        var whole = partly.ImportCheckedAgainst([Written(Refund), Written(Lookup)], At.AddHours(2));

        Assert.False(partly.IsImported());
        Assert.Equal(At.AddHours(2), whole.ImportedAt);
        Assert.Equal(At.AddHours(2), whole.ImportCheckedAgainst([Written(Refund), Written(Lookup)], At.AddHours(3)).ImportedAt);
    }

    [Fact]
    public void A_version_with_a_replay_is_not_replayed_again_and_a_merged_one_is_not_replayed()
    {
        var comparison = Comparison(ChangedOperations.Of([]));
        var catalogue = Catalogue(comparison);
        var replayed = catalogue.WithReplays(VersionReplays.None.With(Opened(comparison)));
        var merged = Catalogue(comparison with { Outcome = comparison.Outcome with { Findings = comparison.Outcome.Findings with { State = new ComparisonState(At, At) } } });

        Assert.Single(catalogue.ReplaysToOpen());
        Assert.Empty(replayed.ReplaysToOpen());
        Assert.Empty(merged.ReplaysToOpen());
    }

    [Fact]
    public void A_version_of_an_Events_API_is_not_replayed_since_it_receives_no_request() =>
        Assert.Empty(Catalogue(Comparison(ChangedOperations.Of([])), ApiProtocol.Events).ReplaysToOpen());

    [Fact]
    public void A_version_proposed_again_with_other_shapes_before_its_merge_has_its_replay_rewritten_until_its_examples_are_imported()
    {
        var first = Comparison(ChangedOperations.Of([]));
        var again = ProposedAgain(first);
        var replays = VersionReplays.Of([Opened(first)]);

        Assert.Empty(Catalogue(first).WithReplays(replays).ReplaysToRewrite());
        var behind = Assert.Single(Catalogue(again).WithReplays(replays).ReplaysToRewrite());
        Assert.Equal(again, behind.Source.Comparison);
        Assert.Equal(new ReplaySelection([Refund], 1), behind.Source.Selection());
        Assert.Empty(Catalogue(again).WithReplays(replays).ReplaysToOpen());
        Assert.Empty(Catalogue(Merged(again)).WithReplays(replays).ReplaysToRewrite());
        Assert.Empty(Catalogue(again).WithReplays(VersionReplays.Of([Opened(first).ImportCheckedAgainst([Written(Refund), Written(Lookup)], At)])).ReplaysToRewrite());
    }

    [Fact]
    public void A_replay_rewritten_keeps_its_pull_request_and_writes_its_new_examples_for_the_new_proposal()
    {
        var first = Comparison(ChangedOperations.Of([]));
        var again = ProposedAgain(first);

        var rewritten = Opened(first).RewrittenFor(again, new ReplaySelection([Refund], 1));

        Assert.Equal(Opened(first).Opening, rewritten.Opening);
        Assert.Equal(new ReplaySelection([Refund], 1), rewritten.Selection);
        Assert.False(rewritten.IsBehind(again));
        Assert.True(rewritten.IsBehind(first));
    }

    [Fact]
    public async Task The_replay_pull_request_of_a_version_proposed_again_is_rewritten_with_its_new_examples_never_opened_again()
    {
        var first = Comparison(ChangedOperations.Of([]));
        var forge = new RecordingReplays();

        var kept = await PassAsync(Catalogue(ProposedAgain(first)).WithReplays(VersionReplays.Of([Opened(first)])), forge);

        var rewrite = Assert.Single(forge.Updated);
        Assert.Empty(forge.Opened);
        Assert.Equal(["ex-remboursement-01"], rewrite.Examples.Written.Select(example => example.Example));
        Assert.Equal(1, rewrite.Examples.Withdrawn);
        var replay = Assert.Single(kept.Replays);
        Assert.Equal(new ReplaySelection([Written(Refund)], 1), replay.Selection);
        Assert.Equal(Opened(first).Opening, replay.Opening);
        Assert.Empty(kept.ReplaysToRewrite());
    }

    [Fact]
    public async Task A_version_proposed_again_with_the_same_examples_leaves_its_replay_pull_request_as_it_is()
    {
        var first = Comparison(ChangedOperations.Of([]));
        var forge = new RecordingReplays();

        var kept = await PassAsync(Catalogue(ProposedAgain(first, ChangedOperations.Of([]))).WithReplays(VersionReplays.Of([Opened(first)])), forge);

        Assert.Empty(forge.Updated);
        Assert.Equal(Opened(first).Selection, Assert.Single(kept.Replays).Selection);
        Assert.Empty(kept.ReplaysToRewrite());
    }

    [Fact]
    public async Task A_replay_pull_request_no_longer_open_keeps_its_examples_and_one_that_does_not_answer_is_rewritten_at_the_next_pass()
    {
        var first = Comparison(ChangedOperations.Of([]));
        var catalogue = Catalogue(ProposedAgain(first)).WithReplays(VersionReplays.Of([Opened(first)]));

        var closed = await PassAsync(catalogue, new RecordingReplays { Open = false });
        var unanswered = await PassAsync(catalogue, new RecordingReplays { Unanswered = true });

        Assert.Equal(Opened(first).Selection, Assert.Single(closed.Replays).Selection);
        Assert.Empty(closed.ReplaysToRewrite());
        Assert.Single(unanswered.ReplaysToRewrite());
    }

    [Fact]
    public void The_replays_are_kept_by_api_then_version()
    {
        var later = Comparison(ChangedOperations.Of([]));
        var earlier = later with
        {
            Outcome = later.Outcome with { Basis = later.Outcome.Basis with { Versions = new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("2.5.0")) } },
        };

        Assert.Equal(["acme-payments 2.5.0", "acme-payments 3.0.0"], VersionReplays.Of([Opened(later), Opened(earlier)]).Select(replay => replay.Replayed.DisplayName()));
    }

    [Fact]
    public void A_replay_is_kept_as_long_as_a_comparison_of_its_version_is_kept()
    {
        var comparison = Comparison(ChangedOperations.Of([]));
        var replays = VersionReplays.None.With(Opened(comparison));

        Assert.Single(replays.KeptFor(VersionComparisons.Of([comparison])));
        Assert.Empty(replays.KeptFor(VersionComparisons.None));
    }

    [Fact]
    public async Task The_replays_are_read_back_whole_from_the_document_of_the_catalogue()
    {
        var directory = Directory.CreateTempSubdirectory("foundry-replays-").FullName;
        try
        {
            var comparison = Comparison(ChangedOperations.Of([]));
            var replay = Domain.Catalogue.VersionReplay.Opened(comparison, new ReplayOpening(new Uri("https://github.com/pr/101"), At), new ReplaySelection([Refund], 1)).ImportCheckedAgainst([Refund], At.AddHours(2));
            var catalogue = Catalogue(comparison).WithReplays(VersionReplays.Of([replay]));
            var store = new FileCatalogueStore(directory, _ => { });

            await store.WriteAsync(catalogue, TestContext.Current.CancellationToken);
            var read = await new FileCatalogueStore(directory, _ => { }).ReadAsync(TestContext.Current.CancellationToken);

            var kept = Assert.Single(read!.Replays);
            Assert.Equal(replay.Proposal, kept.Proposal);
            Assert.Equal(replay.Opening, kept.Opening);
            Assert.Equal(replay.Selection, kept.Selection);
            Assert.Equal(At.AddHours(2), kept.ImportedAt);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task The_replay_pull_request_writes_the_examples_file_of_the_new_version_from_the_target_branch_of_the_proposing_one()
    {
        var forge = new RecordingForge();
        var address = await Replays(forge).OpenAsync(Delivery(withdrawn: 2), TestContext.Current.CancellationToken);

        var (delivery, file) = (Assert.Single(forge.Opened), Assert.Single(forge.Opened[0].Files()));
        Assert.Equal(new Uri("https://github.com/acme/payments-contracts/pull/101"), address);
        Assert.Equal("release/3", delivery.Base().Branch.Value);
        Assert.Equal("foundry/replay/acme-payments-3.0.0", delivery.Branch().Value);
        Assert.Equal("examples/acme-payments-3.0.0.examples.yaml", file.Path);
        Assert.Equal("Replay acme-payments 3.0.0", delivery.Description().Title.Value);
        Assert.EndsWith("2 examples of removed operations, not replayed.", delivery.Description().Body.Value, StringComparison.Ordinal);
        var yaml = new YamlStream();
        yaml.Load(new StringReader(file.Content));
        var example = (YamlMappingNode)((YamlMappingNode)((YamlMappingNode)yaml.Documents[0].RootNode)["operations"])["POST /refunds"]["remboursement-01"];
        Assert.Equal("201", ((YamlScalarNode)example["response"]["status"]).Value);
        Assert.Equal("pay-01", ((YamlScalarNode)example["request"]["body"]["paymentId"]).Value);
        Assert.Equal("application/json", ((YamlScalarNode)example["request"]["headers"]["Content-Type"]).Value);
    }

    [Fact]
    public async Task A_replay_already_opened_from_its_branch_is_not_opened_again()
    {
        var forge = new RecordingForge { Existing = new Uri("https://github.com/acme/payments-contracts/pull/77") };

        var address = await Replays(forge).OpenAsync(Delivery(withdrawn: 0), TestContext.Current.CancellationToken);

        Assert.Equal(forge.Existing, address);
        Assert.Empty(forge.Opened);
    }

    [Fact]
    public async Task The_replay_pull_request_rewritten_writes_its_examples_file_again_on_its_branch_with_the_examples_left_out_counted()
    {
        var forge = new RecordingForge();

        var address = await Replays(forge).UpdateAsync(Delivery(withdrawn: 3), TestContext.Current.CancellationToken);

        var (delivery, file) = (Assert.Single(forge.Updated), Assert.Single(forge.Updated[0].Files()));
        Assert.Equal(new Uri("https://github.com/acme/payments-contracts/pull/101"), address);
        Assert.Empty(forge.Opened);
        Assert.Equal("foundry/replay/acme-payments-3.0.0", delivery.Branch().Value);
        Assert.Equal("examples/acme-payments-3.0.0.examples.yaml", file.Path);
        Assert.EndsWith("3 examples of removed operations, not replayed.", delivery.Description().Body.Value, StringComparison.Ordinal);
        Assert.Null(await Replays(new RecordingForge { Existing = null, Rewritable = false }).UpdateAsync(Delivery(withdrawn: 0), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(async () =>
            await Replays(new RecordingForge { Proposing = null }).UpdateAsync(Delivery(withdrawn: 0), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_proposing_pull_request_no_longer_open_or_a_forge_that_does_not_answer_leaves_the_replay_to_the_next_pass()
    {
        await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(async () =>
            await Replays(new RecordingForge { Proposing = null }).OpenAsync(Delivery(withdrawn: 0), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<CatalogueRepositoryUnavailableException>(async () =>
            await Replays(new RecordingForge { Unanswered = true }).OpenAsync(Delivery(withdrawn: 0), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_pass_that_changes_no_replay_writes_nothing()
    {
        var comparison = Comparison(ChangedOperations.Of([]));
        var store = new KeptCatalogue(Catalogue(comparison).WithReplays(VersionReplays.Of([Opened(comparison)])));

        await RunAsync(store, new RecordingReplays(), new HeldExamples());

        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public async Task A_version_Microcks_holds_none_of_the_examples_of_is_neither_replayed_nor_rewritten()
    {
        var first = Comparison(ChangedOperations.Of([]));
        var forge = new RecordingReplays();
        var opening = new KeptCatalogue(Catalogue(first));
        var rewriting = new KeptCatalogue(Catalogue(ProposedAgain(first)).WithReplays(VersionReplays.Of([Opened(first)])));

        await RunAsync(opening, forge, new HeldExamples { Holds = false });
        await RunAsync(rewriting, forge, new HeldExamples { Holds = false });

        Assert.Empty(forge.Opened);
        Assert.Empty(forge.Updated);
        Assert.Empty(opening.Kept.Replays);
        Assert.Equal(Opened(first).Selection, Assert.Single(rewriting.Kept.Replays).Selection);
    }

    [Fact]
    public async Task A_Microcks_or_a_forge_that_does_not_answer_leaves_every_replay_as_it_was_to_the_next_pass()
    {
        var first = Comparison(ChangedOperations.Of([]));
        var opening = new KeptCatalogue(Catalogue(first));
        var unanswered = new KeptCatalogue(Catalogue(first));
        var waiting = new KeptCatalogue(Catalogue(first).WithReplays(VersionReplays.Of([Opened(first)])));

        await RunAsync(opening, new RecordingReplays(), new HeldExamples { Unanswered = true });
        await RunAsync(unanswered, new RecordingReplays { Unanswered = true }, new HeldExamples());
        await RunAsync(waiting, new RecordingReplays(), new HeldExamples { Unanswered = true });

        Assert.Empty(opening.Kept.Replays);
        Assert.Empty(unanswered.Kept.Replays);
        Assert.False(Assert.Single(waiting.Kept.Replays).IsImported());
        Assert.Equal(0, opening.Writes + unanswered.Writes + waiting.Writes);
    }

    private static ForgeReplayPullRequests Replays(RecordingForge forge) => new(forge.OpenAsync, forge.AddressOfAsync, forge.UpdateAsync, forge, forge);

    /// <summary>One pass of the replays over this catalogue, Microcks holding both examples of v2.4.1, at an hour after <see cref="At"/>; the catalogue it kept.</summary>
    private static async Task<InternalCatalogue> PassAsync(InternalCatalogue catalogue, RecordingReplays forge)
    {
        var store = new KeptCatalogue(catalogue);
        await RunAsync(store, forge, new HeldExamples());
        return store.Kept;
    }

    /// <summary>One pass of the replays over the catalogue this store keeps, at an hour after <see cref="At"/>.</summary>
    private static Task RunAsync(KeptCatalogue store, RecordingReplays forge, HeldExamples microcks) =>
        new PrepareVersionReplaysUseCase(store, microcks, forge, new NoReplayTraffic(), new FixedClock(At.AddHours(1)))
            .HandleAsync(new PrepareVersionReplaysCommand(new PassId(Guid.NewGuid())), TestContext.Current.CancellationToken);

    /// <summary>The same version proposed again, at a later pass, with other shapes: by default, its lookup removed.</summary>
    private static VersionComparison ProposedAgain(VersionComparison comparison, ChangedOperations? operations = null) =>
        comparison with
        {
            Outcome = new ComparisonOutcome(
                comparison.Outcome.Basis with { Print = new ComparisonPrint(new OperationsPrint("print-2.4.1"), new OperationsPrint("print-3.0.0-again")) },
                new ComparisonFindings(ComparisonState.ProposedAt(At.AddMinutes(30)),
                    operations ?? ChangedOperations.Of([Changed("GET /refunds/{refundId}", Change("operation", "removed"))]))),
        };

    private static VersionComparison Merged(VersionComparison comparison) =>
        comparison with { Outcome = comparison.Outcome with { Findings = comparison.Outcome.Findings with { State = new ComparisonState(At, At) } } };

    private static ReplayDelivery Delivery(int withdrawn) => new(
        new PullRequestKey(Repository, new PullRequestNumber(42)), ApiIdentity.Of("acme-payments", "3.0.0"), new ApiVersion("2.4.1"),
        ApiOwner.Of([new TeamSpaceId("payments-team")]),
        new ReplayedExamples([new ReplayableExample("POST /refunds", "remboursement-01",
            new ReplayedRequest([], [KeyValuePair.Create("Content-Type", "application/json")], """{"paymentId":"pay-01","amount":100}"""),
            new ReplayedResponse("201", "application/json", [], """{"id":"ref-01"}"""))],
            withdrawn));

    private static ApiExamples Examples(IEnumerable<ExampleOfOperation> verified, IEnumerable<ExampleOfOperation>? notReplayed = null) =>
        ApiExamples.Of([.. verified.Select(example => Delivered(example, replayed: true)), .. (notReplayed ?? []).Select(example => Delivered(example, replayed: false))]);

    private static DeliveredApiExample Delivered(ExampleOfOperation example, bool replayed) => new(
        example,
        new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", "201"), new ValueList<string>(["dictionary"])),
            new ExampleProof(
                new ExampleEndorsement(new ExampleReviewer("Inès", At), At),
                replayed ? new ExampleReplay(ReplayOutcome.Passed, At) : null)));

    private static VersionComparison Comparison(ChangedOperations operations) => new(
        new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
            new PullRequestKey(Repository, new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                new ComparisonPrint(new OperationsPrint("print-2.4.1"), new OperationsPrint("print-3.0.0"))),
            new ComparisonFindings(ComparisonState.ProposedAt(At), operations)));

    private static ChangedOperation Changed(string key, OperationChange change) =>
        new(new OperationName(new OperationKey(key), null), new OperationChanges([change]));

    private static OperationChange Change(string kind, string sign) =>
        new(new ChangeSite(new ChangePlace(new MessagePart("request"), []), new ChangeFacet(new ChangeKind(kind), new ChangeValue(""))),
            new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict("breaking")));

    private static InternalCatalogue Catalogue(VersionComparison comparison, ApiProtocol? protocol = null) => InternalCatalogue.Of(
        CatalogueEntries.Of([
            new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.4.1"), protocol ?? ApiProtocol.Rest),
                    new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(At)))
                .ExaminedAs(Examples(verified: [Refund, Lookup])),
        ], []),
        new CataloguePass(At, VersionComparisons.Of([comparison])));

    private static Domain.Catalogue.VersionReplay Opened(VersionComparison comparison) =>
        Domain.Catalogue.VersionReplay.Opened(comparison, new ReplayOpening(new Uri("https://github.com/acme/payments-contracts/pull/101"), At), new ReplaySelection([Written(Refund), Written(Lookup)], 0));

    /// <summary>The example as a replay writes it, behind the prefix « ex- » (Q5 of the replayed impact).</summary>
    private static ExampleOfOperation Written(ExampleOfOperation example) => example with { Name = ReplayNames.OfExample(example.Name) };

    /// <summary>The forge of acme/payments-contracts: the proposing pull request open on it, every delivery recorded instead of opened.</summary>
    private sealed class RecordingForge : IRepositoryPullRequestsGateway, ITeamSpaceSettings
    {
        public List<Domain.Proposal.PullRequestDelivery> Opened { get; } = [];

        public List<Domain.Proposal.PullRequestDelivery> Updated { get; } = [];

        public bool Rewritable { get; init; } = true;

        public Uri? Existing { get; init; }

        public OpenPullRequest? Proposing { get; init; } = new(42, new Uri("https://github.com/acme/payments-contracts/pull/42"), "a1b2c3d", "release/3");

        public bool Unanswered { get; init; }

        public ValueTask<Uri> OpenAsync(Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            Opened.Add(delivery);
            return ValueTask.FromResult(new Uri("https://github.com/acme/payments-contracts/pull/101"));
        }

        public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) => ValueTask.FromResult(Existing);

        public ValueTask<Uri?> UpdateAsync(Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken)
        {
            Updated.Add(delivery);
            return ValueTask.FromResult(Rewritable ? new Uri("https://github.com/acme/payments-contracts/pull/101") : null);
        }

        public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken)
        {
            if (Unanswered)
            {
                throw new RepositoryUnavailableException(repository.Forge);
            }

            return ValueTask.FromResult<IReadOnlyList<OpenPullRequest>>(Proposing is { } open ? [open] : []);
        }

        public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<string> PullRequestLanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult("en");

        public ValueTask<GenerationSettings> GenerationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<GenerationSettings?> GenerationIfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<AiChoice> AiChoiceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<DisabledAlgorithms> DisabledAlgorithmsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
    /// <summary>The internal view of the catalogue, kept in memory.</summary>
    private sealed class KeptCatalogue(InternalCatalogue catalogue) : ICatalogueStoreGateway
    {
        public InternalCatalogue Kept { get; private set; } = catalogue;

        public int Writes { get; private set; }

        public Task WriteAsync(InternalCatalogue written, CancellationToken cancellationToken)
        {
            Kept = written;
            Writes++;
            return Task.CompletedTask;
        }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(Kept);
    }

    /// <summary>
    /// Microcks holding « remboursement-01 » and « consultation-01 » of acme-payments v2.4.1, nothing of another version; or
    /// holding none of them, or not answering.
    /// </summary>
    private sealed class HeldExamples : IReplayExamplesGateway
    {
        public bool Holds { get; init; } = true;

        public bool Unanswered { get; init; }

        public ValueTask<IReadOnlyList<ReplayableExample>> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            if (Unanswered)
            {
                throw new CatalogueMicrocksUnavailableException();
            }

            return ValueTask.FromResult<IReadOnlyList<ReplayableExample>>(Holds && api == ApiIdentity.Of("acme-payments", "2.4.1") ? [Replayable(Refund), Replayable(Lookup)] : []);
        }

        private static ReplayableExample Replayable(ExampleOfOperation example) =>
            new(example.Operation.Value, example.Name, new ReplayedRequest([], [], string.Empty), new ReplayedResponse("200", string.Empty, [], string.Empty));
    }

    /// <summary>The replay pull requests, recorded: opened, rewritten while one is open from its branch, or a forge that does not answer.</summary>
    private sealed class RecordingReplays : IReplayPullRequestsGateway
    {
        public List<ReplayDelivery> Opened { get; } = [];

        public List<ReplayDelivery> Updated { get; } = [];

        public bool Open { get; init; } = true;

        public bool Unanswered { get; init; }

        public ValueTask<Uri> OpenAsync(ReplayDelivery delivery, CancellationToken cancellationToken)
        {
            if (Unanswered)
            {
                throw new CatalogueRepositoryUnavailableException();
            }

            Opened.Add(delivery);
            return ValueTask.FromResult(new Uri("https://github.com/acme/payments-contracts/pull/102"));
        }

        public ValueTask<Uri?> UpdateAsync(ReplayDelivery delivery, CancellationToken cancellationToken)
        {
            if (Unanswered)
            {
                throw new CatalogueRepositoryUnavailableException();
            }

            Updated.Add(delivery);
            return ValueTask.FromResult(Open ? new Uri("https://github.com/acme/payments-contracts/pull/101") : null);
        }
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
