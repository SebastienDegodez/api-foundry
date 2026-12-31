using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.PartnerChanges;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The catalogue kept in the directory the replicas share (EP-001-S01, FR-101): its internal view written whole and read
/// back, nothing before the first pass, a document it cannot read counted as none; one replica projects at a time. The
/// document read stays in memory until a pass of any replica replaces it (EP-001-S02, AC-05: 500 APIs under 300 ms), five
/// seconds at most when the file does not tell the pass apart.
/// </summary>
public sealed class FileCatalogueStoreTest : IDisposable
{
    private static readonly DateTimeOffset PassedAt = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-catalogue-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task The_catalogue_written_by_a_pass_is_read_back_whole_and_alone_in_its_folder()
    {
        var catalogue = InternalCatalogue.Of(
        [
            Entry("acme-payments", "2.3.0", ApiOwner.Of([new TeamSpaceId("payments-team")]), new DateTimeOffset(2026, 12, 9, 10, 12, 0, TimeSpan.Zero)),
            Entry("geo-referential", "1.3.0", ApiOwner.Common(), null),
            Entry("legacy-invoices", "1.0.0", ApiOwner.Unknown(), new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)),
        ], PassedAt);

        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);
        var read = await Store().ReadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(catalogue.Entries, read?.Entries);
        Assert.Equal(PassedAt, read?.ProjectedAt);
        Assert.Equal(["internal.json"], Directory.EnumerateFiles(Path.Combine(directory, ".catalogue")).Select(Path.GetFileName));
    }

    /// <summary>
    /// EP-001-S07: each API keeps the examples merged pull requests delivered, those a person reviewed (dated or not) and
    /// those of the team's rule, with or without status; none for an API without one, never written.
    /// </summary>
    [Fact]
    public async Task The_examples_delivered_for_each_API_are_read_back_whole()
    {
        var merged = new DateTimeOffset(2026, 12, 8, 16, 30, 0, TimeSpan.Zero);
        var examples = ApiExamples.Of(
        [
            Delivered("remboursement-total", new ExampleAnswer("nominal", "201"), new ExampleReviewer("Inès Garnier", merged.AddHours(-7).AddMilliseconds(250)), merged),
            Delivered("montant-superieur", new ExampleAnswer("declared-error", null), new ExampleReviewer("Inès Garnier", null), merged),
            Delivered("remboursement-partiel", new ExampleAnswer("nominal", null), null, merged.AddDays(2), once: true),
        ]);
        var catalogue = InternalCatalogue.Of(
        [
            Entry("acme-payments", "2.3.0", ApiOwner.Of([new TeamSpaceId("payments-team")]), null).ExaminedAs(examples),
            Entry("geo-referential", "1.3.0", ApiOwner.Common(), null),
        ], PassedAt);

        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);

        Assert.Equal([examples, ApiExamples.None], (await Store().ReadAsync(TestContext.Current.CancellationToken))?.Entries.Select(entry => entry.Examples));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(
            File.ReadAllText(Path.Combine(directory, ".catalogue", "internal.json")), "\"examples\""));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(directory, ".catalogue", "internal.json")), "\"deliveredOnce\": ?true"));
    }

    /// <summary>
    /// EP-001-S13: each example keeps its last test in Microcks, passed or failed, and when it was launched; an outcome no
    /// version of Foundry writes, or a document written before the last tests were kept, reads as no last test.
    /// </summary>
    [Fact]
    public async Task The_last_test_of_each_example_is_read_back_and_an_unknown_or_absent_one_reads_as_none()
    {
        var merged = new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);
        var passed = new ExampleReplay(ReplayOutcome.Passed, new DateTimeOffset(2026, 12, 8, 6, 10, 0, TimeSpan.Zero));
        var failed = new ExampleReplay(ReplayOutcome.Failed, new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero));
        var catalogue = InternalCatalogue.Of(
        [
            Entry("acme-payments", "2.3.0", ApiOwner.Of([new TeamSpaceId("payments-team")]), null).ExaminedAs(ApiExamples.Of(
            [
                Replayed("refund-25-eur", passed, merged),
                Replayed("refund-over-limit", failed, merged),
            ])),
        ], PassedAt);
        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);

        Assert.Equal([passed, failed], LastTests(await Store().ReadAsync(TestContext.Current.CancellationToken)));

        var file = Path.Combine(directory, ".catalogue", "internal.json");
        var written = File.ReadAllText(file);
        File.WriteAllText(file, written.Replace("\"failed\"", "\"flaky\"", StringComparison.Ordinal));
        Assert.Equal([passed, null], LastTests(await Store().ReadAsync(TestContext.Current.CancellationToken)));

        File.WriteAllText(file, System.Text.RegularExpressions.Regex.Replace(written, ",?\\s*\"lastTest\"\\s*:\\s*\\{[^}]*\\}", string.Empty));
        Assert.Equal([null, null], LastTests(await Store().ReadAsync(TestContext.Current.CancellationToken)));
    }

    private static IEnumerable<ExampleReplay?> LastTests(InternalCatalogue? read) =>
        Assert.Single(read!.Entries).Examples.All.Select(example => example.Trace.Replay);

    private static DeliveredApiExample Replayed(string name, ExampleReplay replay, DateTimeOffset deliveredAt) => new(
        new ExampleOfOperation(new OperationKey("refunds.create"), name),
        new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", "201"), ["dictionary"]),
            new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", deliveredAt.AddDays(-2)), deliveredAt), replay)));

    private static DeliveredApiExample Delivered(string name, ExampleAnswer answer, ExampleReviewer? reviewer, DateTimeOffset deliveredAt, bool once = false) => new(
        new ExampleOfOperation(new OperationKey("refunds.create"), name),
        new ExampleTrace(new ExampleMaking(answer, ["dictionary", "technique"]), new ExampleEndorsement(reviewer, new ExampleDelivery(deliveredAt, once))));

    /// <summary>EP-001-S03: each API keeps the state of its audit, its last successful audit, its last failure, or none.</summary>
    [Fact]
    public async Task The_state_of_the_audit_of_each_API_is_read_back_whole()
    {
        var audited = CatalogueAudit.Succeeded(new AuditedPrint("5e1f"), new FindingCounts(2, 5), PassedAt);
        var catalogue = InternalCatalogue.Of(
        [
            Entry("acme-payments", "2.3.0", ApiOwner.Of([new TeamSpaceId("payments-team")]), null).AuditedAs(audited.Failed(PassedAt.AddMinutes(50))),
            Entry("checkout-carts", "1.0.0", ApiOwner.Of([new TeamSpaceId("checkout-team")]), null).AuditedAs(audited),
            Entry("geo-referential", "1.3.0", ApiOwner.Common(), null).AuditedAs(CatalogueAudit.None.Failed(PassedAt)),
            Entry("legacy-invoices", "1.0.0", ApiOwner.Unknown(), null),
        ], PassedAt);

        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);

        Assert.Equal(catalogue.Entries.Select(entry => entry.Audit), (await Store().ReadAsync(TestContext.Current.CancellationToken))?.Entries.Select(entry => entry.Audit));
    }

    /// <summary>EP-001-S15: each API without contract keeps its proposed contract, its review and its shape; none for the others.</summary>
    [Fact]
    public async Task The_proposed_contract_of_each_API_without_contract_is_read_back_whole()
    {
        var catalogue = InternalCatalogue.Of(CatalogueEntries.Of(
        [
            Entry("acme-payments", "2.3.0", ApiOwner.Of([new TeamSpaceId("payments-team")]), null),
            WithoutContract("label-printer", ProposalReviewState.Rejected, PassedAt.AddDays(-1)),
            WithoutContract("loyalty-points", ProposalReviewState.InReview, null),
            WithoutContract("stock-sync", ProposalReviewState.Accepted, PassedAt.AddHours(-1)),
        ], []), new CataloguePass(PassedAt, VersionComparisons.None));

        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);
        var read = await Store().ReadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(catalogue.Entries, read?.Entries);
        Assert.Equal([null, ProposalReviewState.Rejected, ProposalReviewState.InReview, ProposalReviewState.Accepted], read?.Entries.Select(entry => entry.Proposal?.Review.State));
        Assert.DoesNotContain("reason", File.ReadAllText(Path.Combine(directory, ".catalogue", "internal.json")), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>FR-301, Q3: each API keeps whether Microcks holds its name in one version alone, its first version.</summary>
    [Fact]
    public async Task Whether_each_API_is_a_first_version_is_read_back_whole()
    {
        var catalogue = InternalCatalogue.Of(
        [
            Entry("acme-payments", "2.3.0", ApiOwner.Common(), null),
            Entry("acme-payments", "2.4.1", ApiOwner.Common(), null),
            Entry("geo-referential", "1.3.0", ApiOwner.Common(), null),
        ], PassedAt);

        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);
        var read = (await Store().ReadAsync(TestContext.Current.CancellationToken))?.Entries ?? CatalogueEntries.None;

        Assert.Equal((false, true), (read.IsFirstVersion(new ApiName("acme-payments")), read.IsFirstVersion(new ApiName("geo-referential"))));
    }

    /// <summary>
    /// EP-001-S23: each API keeps the bound repository that carries its contract, with its forge; none for an API whose
    /// importer reads no bound repository, and none in a document written before it was kept.
    /// </summary>
    [Fact]
    public async Task The_bound_repository_of_each_API_is_read_back_with_its_forge()
    {
        var repository = new RepositoryName(Forge.AzureDevOps, "acme/payments/payments-contracts");
        var catalogue = InternalCatalogue.Of(
        [
            new CatalogueEntry(
                new ServedApi(ApiIdentity.Of("acme-payments", "2.3.0"), ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportOrigin(new ImportDate(null), repository))),
            Entry("geo-referential", "1.3.0", ApiOwner.Common(), null),
        ], PassedAt);

        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);
        var read = await Store().ReadAsync(TestContext.Current.CancellationToken);

        Assert.Equal([repository, null], read?.Entries.Select(entry => entry.Import.Repository));
    }

    /// <summary>EP-001-S03: the document is additions only; one written before the audit at the pass reads as never audited.</summary>
    [Fact]
    public async Task A_document_written_before_the_audit_at_the_pass_reads_every_API_as_never_audited()
    {
        Directory.CreateDirectory(Path.Combine(directory, ".catalogue"));
        File.WriteAllText(
            Path.Combine(directory, ".catalogue", "internal.json"),
            "{\"projectedAt\":\"2026-12-09T10:20:00Z\",\"apis\":[{\"name\":\"acme-payments\",\"version\":\"2.3.0\",\"protocol\":\"REST\",\"owner\":{\"knowledge\":\"KNOWN\",\"teams\":[]}}]}");

        var read = await Store().ReadAsync(TestContext.Current.CancellationToken);
        Assert.Equal([CatalogueAudit.None], read?.Entries.Select(entry => entry.Audit));
        Assert.Equal([(RepositoryName?)null], read?.Entries.Select(entry => entry.Import.Repository));
    }

    /// <summary>EP-001-S10: each API keeps its contract / traffic divergences and when they were checked, or no traffic observed.</summary>
    [Fact]
    public async Task The_divergences_of_each_API_are_read_back_whole()
    {
        var catalogue = InternalCatalogue.Of(
        [
            Entry("acme-orders", "1.2.0", ApiOwner.Of([new TeamSpaceId("orders-team")]), null)
                .ObservedAs(TrafficDivergences.Of(new DivergenceCounts(1, 3, 1), PassedAt.AddMinutes(-40), OperationDivergences.Of(
                [
                    new OperationDivergence(new OperationKey("POST /orders"), new DivergenceCounts(1, 2, 1)),
                    new OperationDivergence(new OperationKey("GET /orders/{id}"), new DivergenceCounts(0, 1, 0)),
                ]))),
            Entry("acme-payments", "2.3.0", ApiOwner.Of([new TeamSpaceId("payments-team")]), null)
                .ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), PassedAt.AddHours(-2))),
            Entry("geo-referential", "1.3.0", ApiOwner.Common(), null),
        ], PassedAt);

        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);

        Assert.Equal(catalogue.Entries.Select(entry => entry.Divergences), (await Store().ReadAsync(TestContext.Current.CancellationToken))?.Entries.Select(entry => entry.Divergences));
    }

    /// <summary>EP-001-S21: the divergences no team accepted are read back with their operation, rule, place and the hour first seen.</summary>
    [Fact]
    public async Task The_divergences_no_team_accepted_are_read_back_with_the_hour_first_seen()
    {
        var seen = SeenDivergences.Of([
            new SeenDivergence(new DivergenceSighting(new OperationKey("GET /orders/{id}"), new DivergenceFinding("value-outside-enum", new DivergenceSite("200", "status"))), PassedAt.AddHours(-26)),
            new SeenDivergence(new DivergenceSighting(new OperationKey("POST /orders"), new DivergenceFinding("status-not-declared", new DivergenceSite("409", string.Empty))), PassedAt.AddHours(-2)),
        ]);
        var catalogue = InternalCatalogue.Of(
        [
            Entry("acme-orders", "1.2.0", ApiOwner.Of([new TeamSpaceId("orders-team")]), null)
                .ObservedAs(TrafficDivergences.Of(new DivergenceCounts(1, 1, 0), PassedAt.AddMinutes(-40)).Seeing(seen)),
        ], PassedAt);

        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);

        Assert.Equal(seen, (await Store().ReadAsync(TestContext.Current.CancellationToken))?.Entries.Single().Divergences.Seen);
    }

    /// <summary>EP-001-S10: the document is additions only; one written before the divergences at the pass reads as no traffic observed.</summary>
    [Fact]
    public async Task A_document_written_before_the_divergences_at_the_pass_reads_every_API_as_no_traffic_observed()
    {
        Directory.CreateDirectory(Path.Combine(directory, ".catalogue"));
        File.WriteAllText(
            Path.Combine(directory, ".catalogue", "internal.json"),
            "{\"projectedAt\":\"2026-12-09T10:20:00Z\",\"apis\":[{\"name\":\"acme-payments\",\"version\":\"2.3.0\",\"protocol\":\"REST\",\"owner\":{\"knowledge\":\"KNOWN\",\"teams\":[]}}]}");

        Assert.Equal([TrafficDivergences.NotObserved], (await Store().ReadAsync(TestContext.Current.CancellationToken))?.Entries.Select(entry => entry.Divergences));
    }

    /// <summary>EP-003-S10: the versions proposed available on the mock are read back with their date; a document written before them has none.</summary>
    [Fact]
    public async Task The_versions_available_on_the_mock_are_read_back_with_their_date()
    {
        var comparisons = VersionComparisons.Of([Foundry.UnitTest.ReleaseCalendar.ReleaseCalendarComparisons.Proposing("2.4.1", "3.0.0")]);
        var proposed = ApiIdentity.Of("acme-payments", "3.0.0");
        var availabilities = MockAvailabilities.None.SeenAt(comparisons, new HashSet<ApiIdentity> { proposed }, PassedAt);
        await Store().WriteAsync(InternalCatalogue.Of(
            CatalogueEntries.Of([Entry("acme-payments", "3.0.0", ApiOwner.Common(), null)], []),
            new CataloguePass(PassedAt, new ProposedVersions(comparisons, ProposedFollowUps.None with { Calendar = CalendarFacts.None with { Availabilities = availabilities } }))), TestContext.Current.CancellationToken);

        Assert.Equal(PassedAt, (await Store().ReadAsync(TestContext.Current.CancellationToken))?.Availabilities.Since(proposed));
    }

    /// <summary>What a comparison of an Events API did not compare, and the other names of its channels, are read back; neither is written when there is none.</summary>
    [Fact]
    public async Task What_a_comparison_did_not_compare_is_read_back_and_left_out_when_there_is_none()
    {
        var changed = new ChangedOperation(
            new OperationName(new OperationKey("SEND orders/created"), new OperationId("SUBSCRIBE orders/created") { Others = ["SEND onOrder"] }),
            new OperationChanges([PaymentsProposal.Change("sends", "OrderCreated.payload.amount", "property", "", "removed", "breaking")]));
        var place = new UncomparedPlace(new OperationKey("SEND orders/paid"), PaymentsProposal.Change("sends", "OrderPaid.payload", "format", "Avro", "removed", "").Site);
        var whole = ChangedOperations.Of([changed]);

        var (read, document) = await ComparedAsync(whole.Beside(UncomparedPlaces.Of([.. Enumerable.Repeat(place, 103)])));
        var (bare, without) = await ComparedAsync(ChangedOperations.Of([changed with { Name = new OperationName(changed.Name.Key, new OperationId("SUBSCRIBE orders/created")) }]));

        Assert.Equal((100, 3, place), (read.NotCompared.Named.Count, read.NotCompared.Others, read.NotCompared.Named[^1]));
        Assert.Equal(changed.Name, Assert.Single(read).Name);
        Assert.Contains("\"notCompared\"", document, StringComparison.Ordinal);
        Assert.True(bare.NotCompared.AreNone());
        Assert.Empty(Assert.Single(bare).Name.Identifier!.Others);
        Assert.DoesNotContain("otCompared\"", without, StringComparison.Ordinal);
        Assert.DoesNotContain("\"others\"", without, StringComparison.Ordinal);
    }

    private async Task<(ChangedOperations Read, string Document)> ComparedAsync(ChangedOperations operations)
    {
        var proposing = Foundry.UnitTest.ReleaseCalendar.ReleaseCalendarComparisons.Proposing("2.4.1", "3.0.0");
        var comparison = proposing with { Outcome = proposing.Outcome with { Findings = proposing.Outcome.Findings with { Operations = operations } } };
        await Store().WriteAsync(InternalCatalogue.Of(
            CatalogueEntries.Of([Entry("acme-payments", "2.4.1", ApiOwner.Common(), null)], []), new CataloguePass(PassedAt, VersionComparisons.Of([comparison]))), TestContext.Current.CancellationToken);
        return (Assert.Single((await Store().ReadAsync(TestContext.Current.CancellationToken))!.Comparisons).Outcome.Findings.Operations, File.ReadAllText(Path.Combine(directory, ".catalogue", "internal.json")));
    }

    /// <summary>EP-003-S11: the calls of each version by calling service are read back with the date of their count; a document written before them has none.</summary>
    [Fact]
    public async Task The_calls_of_each_version_by_calling_service_are_read_back_with_their_count_date()
    {
        var calls = VersionCalls.Counted(PassedAt, [
            new VersionCall(ApiIdentity.Of("acme-payments", "2.4.1"), new ServiceName("billing-service"), 870),
            new VersionCall(ApiIdentity.Of("acme-payments", "3.0.0"), new ServiceName("checkout-service"), 1240)]);
        var catalogue = InternalCatalogue.Of(CatalogueEntries.Of([Entry("acme-payments", "2.4.1", ApiOwner.Common(), null)], []), new CataloguePass(PassedAt, VersionComparisons.None));
        await Store().WriteAsync(catalogue, TestContext.Current.CancellationToken);
        Assert.Null((await Store().ReadAsync(TestContext.Current.CancellationToken))?.VersionCalls.CountedAt);

        await Store().WriteAsync(catalogue.WithVersionCalls(calls), TestContext.Current.CancellationToken);

        var read = (await Store().ReadAsync(TestContext.Current.CancellationToken))!.VersionCalls;
        Assert.Equal(PassedAt, read.CountedAt);
        Assert.Equal(calls.ToList(), read.ToList());
    }

    /// <summary>FR-405: the versions the passes saw in force are read back; a document written before them has none.</summary>
    [Fact]
    public async Task The_versions_seen_in_force_are_read_back()
    {
        var first = InternalCatalogue.Of(CatalogueEntries.Of([Entry("acme-payments", "2.3.0", ApiOwner.Common(), null)], []), new CataloguePass(PassedAt, VersionComparisons.None));
        var next = InternalCatalogue.Of(CatalogueEntries.Of([Entry("acme-payments", "2.4.0", ApiOwner.Common(), null)], []), new CataloguePass(PassedAt, VersionComparisons.None));
        await Store().WriteAsync(first, TestContext.Current.CancellationToken);
        Assert.Empty((await Store().ReadAsync(TestContext.Current.CancellationToken))!.InForce);

        await Store().WriteAsync(next.RememberingInForce(await Store().ReadAsync(TestContext.Current.CancellationToken)), TestContext.Current.CancellationToken);

        Assert.Equal([ApiIdentity.Of("acme-payments", "2.3.0"), ApiIdentity.Of("acme-payments", "2.4.0")], (await Store().ReadAsync(TestContext.Current.CancellationToken))!.InForce);
    }

    [Fact]
    public async Task The_versions_set_apart_as_only_proposed_are_read_back()
    {
        var comparisons = VersionComparisons.Of([Foundry.UnitTest.ReleaseCalendar.ReleaseCalendarComparisons.Proposing("2.4.1", "3.0.0")]);
        var held = InternalCatalogue.Of(CatalogueEntries.Of([Entry("acme-payments", "3.0.0", ApiOwner.Common(), null)], []), new CataloguePass(PassedAt, comparisons));

        await Store().WriteAsync(held.RememberingInForce(null), TestContext.Current.CancellationToken);

        var read = (await Store().ReadAsync(TestContext.Current.CancellationToken))!.InForce;
        Assert.Empty(read);
        Assert.Equal([ApiIdentity.Of("acme-payments", "3.0.0")], read.OnlyProposed);
    }

    /// <summary>FR-609: the comparisons a more recent one replaced are read back beside those kept; a document without any does not name them, as before they were kept.</summary>
    [Fact]
    public async Task The_replaced_comparisons_are_read_back_apart()
    {
        var name = new OperationName(new OperationKey("POST /refunds"), new OperationId("refunds.create"));
        var replaced = PaymentsProposal.Of(new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)), "3.0.0", PassedAt,
            [new ChangedOperation(name, new OperationChanges([PaymentsProposal.Change("request", "body.reason", "required", string.Empty, "added", "breaking")]))]).MergedOn(PassedAt.AddDays(1));
        var kept = VersionComparisons.Of([Foundry.UnitTest.ReleaseCalendar.ReleaseCalendarComparisons.Proposing("2.4.1", "3.1.0")]);
        var entries = CatalogueEntries.Of([Entry("acme-payments", "2.4.1", ApiOwner.Common(), null)], []);

        await Store().WriteAsync(InternalCatalogue.Of(entries, new CataloguePass(PassedAt, kept)), TestContext.Current.CancellationToken);
        Assert.DoesNotContain("replaced", File.ReadAllText(Path.Combine(directory, ".catalogue", "internal.json")), StringComparison.OrdinalIgnoreCase);
        Assert.Empty((await Store().ReadAsync(TestContext.Current.CancellationToken))!.Comparisons.Replaced);

        await Store().WriteAsync(InternalCatalogue.Of(entries, new CataloguePass(PassedAt, kept.Replacing([replaced]))), TestContext.Current.CancellationToken);
        var read = (await Store().ReadAsync(TestContext.Current.CancellationToken))!.Comparisons;
        Assert.Equal(["3.1.0"], read.Select(comparison => comparison.Versions().Proposed.Value));
        var back = Assert.Single(read.Replaced);
        Assert.Equal((replaced.Subject, replaced.Versions(), true), (back.Subject, back.Versions(), back.IsMerged()));
        // The guides published are found by it.
        Assert.Equal(MigrationGuideId.Of(replaced, new NamedChange(name, replaced.Outcome.Findings.Operations.Single().Changes.First())),
            MigrationGuideId.Of(back, back.Headline()!));
    }

    [Fact]
    public async Task Before_the_first_pass_there_is_no_catalogue()
    {
        Assert.Null(await Store().ReadAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{\"projectedAt\":\"2026-12-09T10:20:00Z\",\"apis\":[{\"name\":\"acme-payments\",\"version\":\"2.3.0\",\"protocol\":\"REST\",\"owner\":{\"knowledge\":\"PERHAPS\",\"teams\":[]}}]}")]
    public async Task A_document_that_cannot_be_read_counts_as_no_catalogue_and_is_told_by_the_asynchronous_reading(string content)
    {
        Directory.CreateDirectory(Path.Combine(directory, ".catalogue"));
        File.WriteAllText(Path.Combine(directory, ".catalogue", "internal.json"), content);

        Assert.Null(await Store().ReadAsync(TestContext.Current.CancellationToken));
        Assert.Single(skipped);
    }

    [Fact]
    public async Task A_second_asynchronous_reading_without_a_pass_in_between_keeps_the_copy_in_memory()
    {
        var token = TestContext.Current.CancellationToken;
        await Store().WriteAsync(InternalCatalogue.Of([Entry("acme-payments", "2.3.0", ApiOwner.Common(), null)], PassedAt), token);
        var store = Store();

        var first = await store.ReadAsync(token);

        Assert.NotNull(first);
        Assert.Same(first, await store.ReadAsync(token));
    }

    [Fact]
    public async Task A_second_reading_without_a_pass_in_between_does_not_read_the_document_again()
    {
        await Store().WriteAsync(InternalCatalogue.Of([Entry("acme-payments", "2.3.0", ApiOwner.Common(), null)], PassedAt), TestContext.Current.CancellationToken);
        var store = Store();

        Assert.Same(await store.ReadAsync(TestContext.Current.CancellationToken), await store.ReadAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_pass_of_another_replica_on_the_shared_folder_is_read_at_the_next_reading()
    {
        var replica = Store();
        await replica.WriteAsync(InternalCatalogue.Of([Entry("acme-payments", "2.3.0", ApiOwner.Common(), null)], PassedAt), TestContext.Current.CancellationToken);
        Assert.Single((await replica.ReadAsync(TestContext.Current.CancellationToken))?.Entries ?? CatalogueEntries.None);

        await Store().WriteAsync(InternalCatalogue.Of(
            [Entry("acme-payments", "2.3.0", ApiOwner.Common(), null), Entry("acme-geo", "1.3.0", ApiOwner.Common(), null)], PassedAt.AddMinutes(10)), TestContext.Current.CancellationToken);
        var read = await replica.ReadAsync(TestContext.Current.CancellationToken);

        Assert.Equal((2, PassedAt.AddMinutes(10)), (read?.Entries.Count(), read?.ProjectedAt));
    }

    [Fact]
    public async Task A_pass_of_another_replica_the_file_does_not_tell_apart_is_read_once_the_copy_in_memory_is_five_seconds_old()
    {
        var clock = new SteppedClock();
        var replica = new FileCatalogueStore(directory, skipped.Add, clock);
        var document = Path.Combine(directory, ".catalogue", "internal.json");
        await replica.WriteAsync(InternalCatalogue.Of([Entry("acme-payments", "2.3.0", ApiOwner.Common(), null)], PassedAt), TestContext.Current.CancellationToken);
        var writtenAt = File.GetLastWriteTimeUtc(document);
        Assert.Equal("2.3.0", Versions(await replica.ReadAsync(TestContext.Current.CancellationToken)));

        await Store().WriteAsync(InternalCatalogue.Of([Entry("acme-payments", "2.3.1", ApiOwner.Common(), null)], PassedAt), TestContext.Current.CancellationToken);
        File.SetLastWriteTimeUtc(document, writtenAt);
        clock.Advance(TimeSpan.FromMilliseconds(4_999));
        var kept = Versions(await replica.ReadAsync(TestContext.Current.CancellationToken));
        clock.Advance(TimeSpan.FromMilliseconds(1));
        var readAgain = Versions(await replica.ReadAsync(TestContext.Current.CancellationToken));

        Assert.Equal(("2.3.0", "2.3.1"), (kept, readAgain));
    }

    [Fact]
    public async Task A_document_that_cannot_be_read_is_not_kept_and_the_next_pass_is_read()
    {
        Directory.CreateDirectory(Path.Combine(directory, ".catalogue"));
        File.WriteAllText(Path.Combine(directory, ".catalogue", "internal.json"), "{ not json");
        var store = Store();
        Assert.Null(await store.ReadAsync(TestContext.Current.CancellationToken));

        await Store().WriteAsync(InternalCatalogue.Of([Entry("acme-geo", "1.3.0", ApiOwner.Common(), null)], PassedAt), TestContext.Current.CancellationToken);

        Assert.Equal(["acme-geo"], (await store.ReadAsync(TestContext.Current.CancellationToken))?.Entries.Select(entry => entry.Api.Identity.Name.Value));
    }

    [Fact]
    public async Task A_replica_that_finds_the_projection_lock_held_skips_its_asynchronous_pass()
    {
        var passes = 0;
        var projection = new CatalogueProjectionLock(directory);
        Task Counted(CancellationToken stopping)
        {
            passes++;
            return Task.CompletedTask;
        }

        Assert.True(await projection.AloneAsync(Counted, TestContext.Current.CancellationToken));

        bool ran;
        using (new FileStream(Path.Combine(directory, ".catalogue", "projection.lock"), FileMode.Open, FileAccess.Write, FileShare.None))
        {
            ran = await projection.AloneAsync(Counted, TestContext.Current.CancellationToken);
        }

        Assert.False(ran);
        Assert.Equal(1, passes);
        Assert.True(await projection.AloneAsync(Counted, TestContext.Current.CancellationToken));
        Assert.Equal(2, passes);
    }

    private FileCatalogueStore Store() => new(directory, skipped.Add);

    private static string Versions(InternalCatalogue? catalogue) =>
        string.Join(", ", (catalogue?.Entries ?? CatalogueEntries.None).Select(entry => entry.Api.Identity.Version.Value));

    private static CatalogueEntry WithoutContract(string name, ProposalReviewState state, DateTimeOffset? decidedAt) =>
        CatalogueEntry.WithoutContract(
            new ServedApi(ApiIdentity.Of(name, "0.1.0"), ApiProtocol.Rest),
            ApiOwner.Of([new TeamSpaceId(name + "-team")]),
            new ContractProposal(
                new Foundry.Domain.Catalogue.ProposalReview(state, new ReviewDates(PassedAt.AddDays(-3), decidedAt)),
                new ProposedShape([new ShapeOperation(new ShapeRoute("POST", "/" + name), [new ShapeField(new FieldSpot("response 201", "lines[].sku"), new FieldKind(false, ["string", "null"]))])])));

    private static CatalogueEntry Entry(string name, string version, ApiOwner owner, DateTimeOffset? importedAt) =>
        new(new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(importedAt)));
}

/// <summary>A clock whose timestamps move only when the test moves them, one tick a tenth of a microsecond.</summary>
internal sealed class SteppedClock : TimeProvider
{
    private long now;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => now;

    public void Advance(TimeSpan elapsed) => now += elapsed.Ticks;
}
