using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using System.Text.Json;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// One suite of the catalogue, the traffic counts and the divergence decisions, played against each adapter an instance
/// may choose (#617, AC-04): the files of <c>foundry.decisions.directory</c> and the SQLite database whose schema the
/// chart's schema project gives. Each adapter is built as a start of Foundry builds it, from <c>foundry.storage.mode</c>;
/// a new start reads what an earlier one wrote. The projection lock lets one pass run at a time in every mode. Linked into
/// Foundry.IntegrationTest, where it plays against PostgreSQL too (#618, AC-05).
/// </summary>
public abstract class CatalogueStoresContractTests : IDisposable
{
    protected static readonly DateTimeOffset PassedAt = new(2027, 1, 6, 10, 30, 0, TimeSpan.Zero);
    protected static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly OperationKey Refunds = new("POST /refunds");

    private static readonly CatalogueOperationDescription Described = new(
    [
        new CatalogueOperation("POST /refunds", "refunds.create", "remboursements",
        [
            new CatalogueField("amount", "body", new CatalogueFieldType("integer", null, null, "centimes"), true,
                new CatalogueFieldRules([], new CatalogueBound("1", false), new CatalogueBound("99999999", false), null, null, null, null, null)),
        ]) { Mocked = true, Reviewed = false },

        // As a document kept before it was told whether its mock answers and an example of it was reviewed.
        new CatalogueOperation("GET /refunds", null, null, []),
    ])
    {
        Compared = new CatalogueTrafficComparison(PassedAt.AddDays(-2), Settled: true),
        ChangesTold = false,
    };

    private static readonly OperationsTraffic Counted = new(PassedAt, [new OperationTraffic("POST /refunds", 1284, [new FieldTraffic("amount", 1284)])]);

    protected static readonly OperationsTraffic NoCount = new(PassedAt, []);

    /// <summary>The request of the reviewed example « remboursement-nominal » of refunds.create, kept beside the operations (EP-001-S08).</summary>
    private static readonly IReadOnlyList<ImportedExampleRequest> Requested =
    [
        new("POST /refunds", "remboursement-nominal", "POST", "/refunds", string.Empty,
            new Dictionary<string, string> { ["Content-Type"] = "application/json" }, """{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}"""),
    ];

    /// <summary>The statement that keeps a decision of payments-team under a rule this version does not know.</summary>
    protected const string DecisionNobodyReads =
        "INSERT INTO divergence_decisions (team_space, api, version, operation, part, location, field, rule, choice, decider, decided_at) "
        + "VALUES ('payments-team', 'acme-payments', '2.3.0', 'POST /refunds', 'request', 'body', '[\"note\"]', 'a-later-rule', 'rule-ignored', 'Inès', '2027-01-06T10:00:00Z')";

    /// <summary>Keeps a decision of payments-team no start can read, as a later version or a crash leaves one.</summary>
    protected abstract Task WriteADecisionNobodyReadsAsync();

    /// <summary>The statement that keeps counts of payments-team cut in the middle.</summary>
    protected const string CountsNobodyReads = "INSERT INTO replica_traffic_counts (team_space, replica, document) VALUES ('payments-team', 'replica-1', '{ torn')";

    /// <summary>Keeps counts of payments-team no start can read, the only ones of the instance.</summary>
    protected abstract Task WriteCountsNobodyReadsAsync();

    protected string Folder { get; } = Directory.CreateTempSubdirectory("foundry-catalogue-stores-").FullName;

    protected string DecisionsDirectory => Path.Combine(Folder, "decisions");

    /// <summary>The settings of a start in this suite's mode.</summary>
    protected abstract Dictionary<string, string?> Settings();

    [Fact]
    public async Task Before_the_first_pass_there_is_no_catalogue_no_operations_no_counts_and_no_decision()
    {
        var stores = Start();

        Assert.Null(await stores.Catalogue.ReadAsync(TestContext.Current.CancellationToken));
        Assert.Null(await stores.Operations.ReadAsync(AcmePayments, TestContext.Current.CancellationToken));
        Assert.Null(await stores.Counts.FindAsync(Payments, new ReplicaId("replica-1"), TestContext.Current.CancellationToken));
        Assert.Empty(await stores.Counts.AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await stores.Counts.TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Null(await stores.Sums.ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await stores.Divergences.DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_catalogue_a_pass_wrote_is_read_whole_by_a_new_start()
    {
        var catalogue = Catalogue(PassedAt, "acme-payments", "geo-referential")
            .WithEach(entry => entry.Api.Identity == AcmePayments
                ? entry.ExaminedAs(ApiExamples.None with { ReadWhole = false }).ObservedAs(TrafficDivergences.Of(new DivergenceCounts(1, 2, 1), PassedAt).ReadInPart())
                : entry.ObservedAs(TrafficDivergences.NotObserved.ReadInPart()));

        await Start().Catalogue.WriteAsync(catalogue, TestContext.Current.CancellationToken);
        var read = await Start().Catalogue.ReadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(catalogue.Entries, read?.Entries);
        Assert.Equal(PassedAt, read?.ProjectedAt);
    }

    [Fact]
    public async Task A_start_that_read_the_catalogue_reads_the_one_a_later_pass_wrote()
    {
        var reader = Start();
        await Start().Catalogue.WriteAsync(Catalogue(PassedAt, "acme-payments"), TestContext.Current.CancellationToken);
        Assert.Single((await reader.Catalogue.ReadAsync(TestContext.Current.CancellationToken))!.Entries);

        await Start().Catalogue.WriteAsync(Catalogue(PassedAt.AddMinutes(10), "acme-payments", "geo-referential", "legacy-invoices"), TestContext.Current.CancellationToken);

        var read = await reader.Catalogue.ReadAsync(TestContext.Current.CancellationToken);
        Assert.Equal((3, PassedAt.AddMinutes(10)), (read?.Entries.Count(), read?.ProjectedAt));
    }

    [Fact]
    public async Task The_async_members_keep_and_read_the_catalogue_and_the_operations_as_the_sync_ones_do()
    {
        var token = TestContext.Current.CancellationToken;
        var catalogue = Catalogue(PassedAt, "acme-payments", "geo-referential");

        var store = Start().Catalogue;
        Assert.Null(await store.ReadAsync(token));
        await store.WriteAsync(catalogue, token);
        var read = await store.ReadAsync(token);
        Assert.Equal(catalogue.Entries, read?.Entries);
        Assert.Equal(PassedAt, read?.ProjectedAt);
        Assert.Same(read, await store.ReadAsync(token));

        await Start().Operations.WriteAsync(AcmePayments, Described, Counted, [], token);
        Assert.Equal(Text(Described), Text(await Start().Operations.ReadAsync(AcmePayments, token)));
        Assert.Equal(JsonSerializer.Serialize(Counted), JsonSerializer.Serialize(await Start().Operations.TrafficOfAsync(AcmePayments, token)));
        Assert.Null(await Start().Operations.TrafficOfAsync(ApiIdentity.Of("acme-payments", "2.4.0"), token));
        Assert.Null(await Start().Operations.ReadAsync(ApiIdentity.Of("acme-payments", "2.4.0"), token));
    }

    /// <summary>FR-607: the services the traffic of these APIs names, whatever their version; none known is not none readable.</summary>
    [Fact]
    public async Task The_consumers_of_these_APIs_are_read_together_whatever_their_version()
    {
        var token = TestContext.Current.CancellationToken;
        ApiName[] apis = [AcmePayments.Name, new("acme-orders"), new("acme-billing"), new("acme-new")];
        Assert.Empty((await Consumers().ConsumersAsync(apis, token))!);

        static OperationsTraffic Called(params string[] services) => new(PassedAt, [new OperationTraffic("POST /refunds", 1284, []) { Consumers = [.. services.Select(service => new ConsumerTraffic(service, 1))] }]);
        await Start().Operations.WriteAsync(AcmePayments, Described, Called("checkout-service", "cart-service"), [], token);
        await Start().Operations.WriteAsync(ApiIdentity.Of("acme-orders", "1.0.0"), Described, Called("ledger-service", "cart-service"), [], token);
        await Start().Operations.WriteAsync(ApiIdentity.Of("acme-billing", "1.0.0"), Described, NoCount, [], token);

        // One gone from the catalogue is asked for by no one: its callers do not count.
        await Start().Operations.WriteAsync(ApiIdentity.Of("acme-legacy", "1.0.0"), Described, Called("legacy-service"), [], token);

        Assert.Equal(["cart-service", "checkout-service", "ledger-service"], (await Consumers().ConsumersAsync(apis, token))!.Order(StringComparer.Ordinal));
    }

    private IKeptConsumersGateway Consumers() => (IKeptConsumersGateway)Start().Operations;

    [Fact]
    public async Task The_operations_of_an_API_are_read_for_the_version_described_only_and_replaced_by_a_later_pass()
    {
        await Start().Operations.WriteAsync(AcmePayments, Described, Counted, Requested, TestContext.Current.CancellationToken);

        Assert.Equal(Text(Described), Text(await Start().Operations.ReadAsync(AcmePayments, TestContext.Current.CancellationToken)));
        Assert.Equal(JsonSerializer.Serialize(Counted), JsonSerializer.Serialize(await Start().Operations.TrafficOfAsync(AcmePayments, TestContext.Current.CancellationToken)));
        Assert.Null(await Start().Operations.TrafficOfAsync(ApiIdentity.Of("acme-payments", "2.4.0"), TestContext.Current.CancellationToken));
        Assert.Null(await Start().Operations.ReadAsync(ApiIdentity.Of("acme-payments", "2.4.0"), TestContext.Current.CancellationToken));
        Assert.Null(await Start().Operations.ReadAsync(ApiIdentity.Of("acme-orders", "2.3.0"), TestContext.Current.CancellationToken));
        Assert.Equal(JsonSerializer.Serialize(Requested), JsonSerializer.Serialize(await Start().Operations.ExampleRequestsOfAsync(AcmePayments, TestContext.Current.CancellationToken)));
        Assert.Empty(await Start().Operations.ExampleRequestsOfAsync(ApiIdentity.Of("acme-payments", "2.4.0"), TestContext.Current.CancellationToken));

        Assert.Empty(await Start().Operations.AnswersOfAsync(AcmePayments, TestContext.Current.CancellationToken));

        await Start().Operations.WriteAsync(ApiIdentity.Of("acme-payments", "2.4.0"), new CatalogueOperationDescription([]) { Answers = [new CatalogueAnswer("GET /a", "200", ["id"])] },
            NoCount, [], TestContext.Current.CancellationToken);

        Assert.Equal("id", Assert.Single(Assert.Single(await Start().Operations.AnswersOfAsync(ApiIdentity.Of("acme-payments", "2.4.0"), TestContext.Current.CancellationToken)).Fields));
        Assert.Empty(await Start().Operations.AnswersOfAsync(AcmePayments, TestContext.Current.CancellationToken));

        Assert.Null(await Start().Operations.ReadAsync(AcmePayments, TestContext.Current.CancellationToken));
        Assert.Empty((await Start().Operations.ReadAsync(ApiIdentity.Of("acme-payments", "2.4.0"), TestContext.Current.CancellationToken))!.Operations);
    }

    [Fact]
    public async Task The_counts_of_each_replica_are_read_by_their_team_space_only_in_the_order_of_their_replicas()
    {
        var stores = Start();
        await stores.Counts.SaveAsync(Counts(Payments, "replica-b", 3), TestContext.Current.CancellationToken);
        await stores.Counts.SaveAsync(Counts(Payments, "replica-a-2", 5), TestContext.Current.CancellationToken);
        await stores.Counts.SaveAsync(Counts(Payments, "replica-a", 4), TestContext.Current.CancellationToken);
        await stores.Counts.SaveAsync(Counts(Claims, "replica-a", 7), TestContext.Current.CancellationToken);

        var again = Start();

        Assert.Equal(["replica-a-2", "replica-a", "replica-b"], (await again.Counts.AllInAsync(Payments, TestContext.Current.CancellationToken)).Select(ReplicaOf));
        Assert.Equal(Recorded(Counts(Payments, "replica-a", 4)), Recorded((await again.Counts.FindAsync(Payments, new ReplicaId("replica-a"), TestContext.Current.CancellationToken))!));
        Assert.Equal(Recorded(Counts(Claims, "replica-a", 7)), Recorded((await again.Counts.FindAsync(Claims, new ReplicaId("replica-a"), TestContext.Current.CancellationToken))!));
        Assert.Equal(new HashSet<TeamSpaceId> { Payments, Claims }, await again.Counts.TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_counts_of_a_replica_saved_again_replace_its_former_ones_and_once_removed_are_no_longer_read()
    {
        var stores = Start();
        await stores.Counts.SaveAsync(Counts(Payments, "replica-1", 3), TestContext.Current.CancellationToken);
        await stores.Counts.SaveAsync(Counts(Payments, "replica-2", 3), TestContext.Current.CancellationToken);

        await Start().Counts.SaveAsync(Counts(Payments, "replica-1", 9), TestContext.Current.CancellationToken);
        await Start().Counts.RemoveAsync(Counts(Payments, "replica-2", 3), TestContext.Current.CancellationToken);

        Assert.Equal(Recorded(Counts(Payments, "replica-1", 9)), Recorded(Assert.Single((await Start().Counts.AllInAsync(Payments, TestContext.Current.CancellationToken)))));
        Assert.Null(await stores.Counts.FindAsync(Payments, new ReplicaId("replica-2"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_team_space_whose_counts_all_expired_is_still_summed_so_that_its_sum_empties()
    {
        var stores = Start();
        await stores.Counts.SaveAsync(Counts(Payments, "replica-1", 3), TestContext.Current.CancellationToken);
        await stores.Sums.WriteAsync(Payments, Sum(3), TestContext.Current.CancellationToken);

        await stores.Counts.RemoveAsync(Counts(Payments, "replica-1", 3), TestContext.Current.CancellationToken);

        Assert.Equal(new HashSet<TeamSpaceId> { Payments }, await Start().Counts.TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await Start().Counts.AllInAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_sum_a_pass_wrote_is_read_whole_by_its_team_space_only_and_replaced_by_the_next()
    {
        var first = Sum(3);
        await Start().Sums.WriteAsync(Payments, first, TestContext.Current.CancellationToken);
        Assert.Equal(first, await Start().Sums.ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await Start().Sums.ReadAsync(Claims, TestContext.Current.CancellationToken));

        var next = Sum(9);
        await Start().Sums.WriteAsync(Payments, next, TestContext.Current.CancellationToken);

        Assert.Equal(next, await Start().Sums.ReadAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Divergence_decisions_are_read_in_the_order_kept_by_their_team_space_only_at_most_the_limit()
    {
        var stores = Start();
        Assert.True(await stores.Divergences.RecordAsync(Payments, Decided("status", DivergenceChoice.ContractOutdated, PassedAt, "Inès"), 10, _ => true, TestContext.Current.CancellationToken));
        Assert.True(await stores.Divergences.RecordAsync(Claims, Decided("total", DivergenceChoice.RuleIgnored, PassedAt, "Malik"), 10, _ => true, TestContext.Current.CancellationToken));
        Assert.True(await stores.Divergences.RecordAsync(Payments, Decided("total", DivergenceChoice.RuleIgnored, PassedAt.AddMilliseconds(250), "Zoé"), 10, _ => true, TestContext.Current.CancellationToken));

        var again = Start();

        Assert.Equal([Decided("status", DivergenceChoice.ContractOutdated, PassedAt, "Inès"), Decided("total", DivergenceChoice.RuleIgnored, PassedAt.AddMilliseconds(250), "Zoé")],
            await again.Divergences.DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));
        Assert.Equal([Decided("status", DivergenceChoice.ContractOutdated, PassedAt, "Inès")], await again.Divergences.DecisionsAsync(Payments, 1, TestContext.Current.CancellationToken));
        Assert.Equal([Decided("total", DivergenceChoice.RuleIgnored, PassedAt, "Malik")], await again.Divergences.DecisionsAsync(Claims, 10, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_divergence_decision_the_journal_does_not_admit_is_not_kept_and_the_check_reads_at_most_the_limit()
    {
        var stores = Start();
        await stores.Divergences.RecordAsync(Payments, Decided("status", DivergenceChoice.ContractOutdated, PassedAt), 10, _ => true, TestContext.Current.CancellationToken);
        await stores.Divergences.RecordAsync(Payments, Decided("total", DivergenceChoice.RuleIgnored, PassedAt), 10, _ => true, TestContext.Current.CancellationToken);
        var seen = -1;

        var kept = await Start().Divergences.RecordAsync(Payments, Decided("note", DivergenceChoice.RuleIgnored, PassedAt), 1, held =>
        {
            seen = held.Count;
            return false;
        }, TestContext.Current.CancellationToken);

        Assert.False(kept);
        Assert.Equal(1, seen);
        Assert.Equal(2, (await Start().Divergences.DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken)).Count);
    }

    [Fact]
    public async Task Two_starts_deciding_the_same_divergence_at_once_keep_it_once()
    {
        var first = Start();
        var second = Start();
        var decided = Decided("status", DivergenceChoice.ContractOutdated, PassedAt);
        using var never = new ManualResetEventSlim();
        bool Unrepeated(IReadOnlyList<DivergenceDecided> held)
        {
            // The check lasts long enough for the other start to decide meanwhile, were the journal not locked.
            never.Wait(TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);
            return !held.Contains(decided);
        }

        var kept = await Task.WhenAll(new[] { first, second }.Select(stores =>
            Task.Run(async () => await stores.Divergences.RecordAsync(Payments, decided, 10, Unrepeated, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken)));

        Assert.Equal(1, kept.Count(record => record));
        Assert.Equal([decided], await Start().Divergences.DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_divergences_counted_tell_whether_the_counts_and_the_decisions_were_all_read()
    {
        var token = TestContext.Current.CancellationToken;
        await Start().Counts.SaveAsync(Counts(Payments, "replica-1", 3), token);
        using var start = new ServiceCollection().AddStateStorageModule(new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build()).BuildServiceProvider();
        var counts = new DivergenceCountsToldWhole(start.GetRequiredService<TrafficRecords>(), DivergenceDecisionsBound.Default);
        Assert.Equal((1, true), await ReadAsync());

        await WriteADecisionNobodyReadsAsync();
        Assert.Equal((1, false), await ReadAsync());
        Assert.Equal((1, false), await ReadAsync());

        async Task<(int Apis, bool Whole)> ReadAsync() => await counts.ReadSinceAsync(PassedAt.AddDays(-7), token) is var read ? (read.Apis.Count, read.Whole) : default;
    }

    [Fact]
    public async Task The_counts_nobody_can_read_are_told_even_when_no_API_is_left()
    {
        // A first start creates the tables of a database.
        Assert.Empty(await Start().Counts.TeamSpacesAsync(TestContext.Current.CancellationToken));
        await WriteCountsNobodyReadsAsync();
        using var start = new ServiceCollection().AddStateStorageModule(new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build()).BuildServiceProvider();

        var read = await new DivergenceCountsToldWhole(start.GetRequiredService<TrafficRecords>(), DivergenceDecisionsBound.Default)
            .ReadSinceAsync(PassedAt.AddDays(-7), TestContext.Current.CancellationToken);

        Assert.Empty(read.Apis);
        Assert.False(read.Whole);
    }

    [Fact]
    public async Task One_asynchronous_pass_of_the_projection_runs_at_a_time()
    {
        var projection = Start().Projection;
        var running = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var first = projection.AloneAsync(async stopping =>
        {
            running.SetResult();
            await release.Task.WaitAsync(stopping);
        }, TestContext.Current.CancellationToken);
        await running.Task.WaitAsync(TestContext.Current.CancellationToken);

        var second = await projection.AloneAsync(_ => Task.CompletedTask, TestContext.Current.CancellationToken);
        release.SetResult();

        Assert.False(second);
        Assert.True(await first);
        Assert.True(await projection.AloneAsync(_ => Task.CompletedTask, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_cancelled_token_stops_the_asynchronous_pass_before_it_runs()
    {
        var projection = Start().Projection;
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var ran = false;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => projection.AloneAsync(_ =>
        {
            ran = true;
            return Task.CompletedTask;
        }, cancelled.Token));

        Assert.False(ran);
        Assert.True(await projection.AloneAsync(_ => Task.CompletedTask, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_token_of_the_projection_reaches_the_asynchronous_pass_and_its_cancellation_releases_the_lock()
    {
        var projection = Start().Projection;
        using var stopping = new CancellationTokenSource();

        var pass = projection.AloneAsync(async token =>
        {
            await stopping.CancelAsync();
            await Task.Delay(Timeout.Infinite, token);
        }, stopping.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pass);
        Assert.True(await projection.AloneAsync(_ => Task.CompletedTask, TestContext.Current.CancellationToken));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>The adapters of one start of Foundry in this suite's mode.</summary>
    internal Stores Start()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build();
        var provider = new ServiceCollection().AddStateStorageModule(configuration).BuildServiceProvider();
        return new Stores(provider.GetRequiredService<ICatalogueStoreGateway>(), provider.GetRequiredService<IApiOperationsStoreGateway>(),
            provider.GetRequiredService<IReplicaTrafficCountsRepository>(), provider.GetRequiredService<ISummedTrafficCountsGateway>(),
            provider.GetRequiredService<IDivergenceDecisionJournalGateway>(), provider.GetRequiredService<ICatalogueProjectionLock>());
    }

    protected static InternalCatalogue Catalogue(DateTimeOffset projectedAt, params string[] names) => InternalCatalogue.Of(
        [.. names.Select(name => new CatalogueEntry(new ServedApi(ApiIdentity.Of(name, "2.3.0"), ApiProtocol.Rest),
            new ApiImport(ApiOwner.Of([Payments]), new ImportDate(projectedAt.AddDays(-1)))))],
        projectedAt);

    protected static ReplicaTrafficCounts Counts(TeamSpaceId team, string replica, int calls)
    {
        var hour = new DateTimeOffset(2027, 1, 6, 9, 0, 0, TimeSpan.Zero);
        return ReplicaTrafficCounts.Recall(team, new ReplicaId(replica), new CountedReceptions(
            new CountedPeriod(new CountingSince(hour), hour.AddMinutes(10)),
            HourlyCounts.Of([KeyValuePair.Create(new ApiHour(AcmePayments, CountedHour.Of(hour)), ApiTrafficCounts.Of(
            [
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(Refunds), new CallCount(calls)),
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedField(Refunds, new BodyFieldPlace("request", new FieldPath(["amount"]))), new CallCount(calls)),
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedDivergence(Refunds, new DivergenceKey(
                    new DivergencePlace("request", new DivergenceField(DivergenceLocation.Body, new FieldPath(["note"]))), DivergenceRule.FieldNotDeclared)), new CallCount(1)),
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedCaller(Refunds, new CallerName("checkout-service")), new CallCount(calls)),
            ]))])));
    }

    protected static SummedTrafficCounts Sum(int calls) =>
        SummedTrafficCounts.Of(PassedAt, RetentionPeriod.OfDays(7), Counts(Payments, "replica-1", calls).AddTo(TrafficSum.None(), PassedAt.AddDays(-7)));

    protected static DivergenceDecided Decided(string field, DivergenceChoice choice, DateTimeOffset at, string decider = "Inès") => new(
        new DivergenceVerdict(
            new DivergenceSubject(AcmePayments,
                new DivergencePoint(Refunds,
                    new DivergenceKey(new DivergencePlace("response.200", new DivergenceField(DivergenceLocation.Body, new FieldPath(new ValueList<string>([field, "code"])))),
                        DivergenceRule.ValueOutsideEnum))),
            choice),
        new DivergenceStamp(new Decider(decider), at));

    private static string ReplicaOf(ReplicaTrafficCounts counts) => Recorded(counts).Split(' ')[0];

    /// <summary>What the counts tell of themselves: their replica, then their team space, period and counts, ordered.</summary>
    private static string Recorded(ReplicaTrafficCounts counts)
    {
        var recording = new Recording();
        counts.RecordTo(recording);
        return recording.Replica + " " + string.Join(" | ", recording.Lines.Order(StringComparer.Ordinal));
    }

    private static string Text(CatalogueOperationDescription? description) => description is null ? "none" : JsonSerializer.Serialize(description);

    internal sealed record Stores(
        ICatalogueStoreGateway Catalogue,
        IApiOperationsStoreGateway Operations,
        IReplicaTrafficCountsRepository Counts,
        ISummedTrafficCountsGateway Sums,
        IDivergenceDecisionJournalGateway Divergences,
        ICatalogueProjectionLock Projection);

    private sealed class Recording : IReplicaTrafficCountsRecording
    {
        public string Replica { get; private set; } = string.Empty;

        public List<string> Lines { get; } = [];

        public void Identity(TeamSpaceId teamSpaceId, ReplicaId replica)
        {
            Replica = replica.Value;
            Lines.Add(teamSpaceId.Value);
        }

        public void Period(CountedPeriod period) => Lines.Add(period.ToString());

        public ITrafficCountsRecording Hour(ApiHour hour) => new HourLines(hour, Lines);
    }

    private sealed class HourLines(ApiHour hour, List<string> lines) : ITrafficCountsRecording
    {
        public void Operation(OperationKey operation, CallCount calls) => Add(operation + " calls", calls);

        public void Field(OperationKey operation, BodyFieldPlace field, CallCount calls) => Add(operation + " " + field, calls);

        public void Divergence(OperationKey operation, DivergenceKey divergence, CallCount calls) => Add(operation + " " + divergence, calls);

        public void Caller(OperationKey operation, CallerName caller, CallCount calls) => Add(operation + " called by " + caller.Value, calls);

        private void Add(string counted, CallCount calls) => lines.Add(hour + " " + counted + " " + calls.Value.ToString(CultureInfo.InvariantCulture));
    }
}
