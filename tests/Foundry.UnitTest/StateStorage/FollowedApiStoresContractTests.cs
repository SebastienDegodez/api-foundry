using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// What Foundry follows of an API between its versions, kept by each adapter an instance may choose and read back by a new
/// start: the last comparison with its traffic, whether its last change was told, and whether every count and every decision of
/// the traffic was read. Linked into Foundry.IntegrationTest, where it plays against PostgreSQL too.
/// </summary>
public abstract class FollowedApiStoresContractTests : IDisposable
{
    /// <summary>The statement that keeps a decision of payments-team under a rule this version does not know.</summary>
    protected const string DecisionNobodyReads =
        "INSERT INTO divergence_decisions (team_space, api, version, operation, part, location, field, rule, choice, decider, decided_at) "
        + "VALUES ('payments-team', 'acme-payments', '2.3.0', 'POST /refunds', 'request', 'body', '[\"note\"]', 'a-later-rule', 'rule-ignored', 'Inès', '2027-01-06T10:00:00Z')";

    /// <summary>The statement that keeps counts of payments-team cut in the middle.</summary>
    protected const string CountsNobodyReads = "INSERT INTO replica_traffic_counts (team_space, replica, document) VALUES ('payments-team', 'replica-1', '{ torn')";

    private static readonly DateTimeOffset PassedAt = new(2027, 1, 6, 10, 30, 0, TimeSpan.Zero);
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly List<ServiceProvider> starts = [];

    protected string Folder { get; } = Directory.CreateTempSubdirectory("foundry-followed-stores-").FullName;

    protected string DecisionsDirectory => Path.Combine(Folder, "decisions");

    /// <summary>The settings of a start in this suite's mode.</summary>
    protected abstract Dictionary<string, string?> Settings();

    /// <summary>Keeps a decision of payments-team no start can read, as a later version or a crash leaves one.</summary>
    protected abstract Task WriteADecisionNobodyReadsAsync();

    /// <summary>Keeps counts of payments-team no start can read, the only ones of the instance.</summary>
    protected abstract Task WriteCountsNobodyReadsAsync();

    [Fact]
    public async Task The_last_comparison_with_the_traffic_and_the_change_told_are_read_back_and_stay_unknown_when_never_told()
    {
        var token = TestContext.Current.CancellationToken;
        var geo = ApiIdentity.Of("geo-referential", "2.3.0");
        var before = new CatalogueOperationDescription([new CatalogueOperation("POST /refunds", null, null, [])]);
        var followed = before with { Compared = new CatalogueTrafficComparison(PassedAt.AddDays(-2), Settled: true), ChangesTold = false };

        await Start<IApiOperationsStoreGateway>().WriteAsync(AcmePayments, followed, new OperationsTraffic(PassedAt, []), [], token);
        await Start<IApiOperationsStoreGateway>().WriteAsync(geo, before, new OperationsTraffic(PassedAt, []), [], token);
        var read = await Start<IApiOperationsStoreGateway>().ReadAsync(AcmePayments, token);
        var untold = await Start<IApiOperationsStoreGateway>().ReadAsync(geo, token);

        Assert.Equal(JsonSerializer.Serialize(followed), JsonSerializer.Serialize(read));
        Assert.Equal((followed.Compared, false), (read!.Compared, read.ChangesTold));
        Assert.Equal((null, null), (untold!.Compared, untold.ChangesTold));
    }

    [Fact]
    public async Task The_traffic_of_an_API_read_in_part_is_read_back_so_whether_some_was_seen_or_not()
    {
        var token = TestContext.Current.CancellationToken;
        var catalogue = InternalCatalogue.Of(
        [
            Entry("acme-payments").ObservedAs(TrafficDivergences.Of(new DivergenceCounts(1, 2, 1), PassedAt).ReadInPart()),
            Entry("geo-referential").ObservedAs(TrafficDivergences.NotObserved.ReadInPart()),
            Entry("acme-orders").ObservedAs(TrafficDivergences.Of(new DivergenceCounts(1, 2, 1), PassedAt)),
        ], PassedAt);

        await Start<ICatalogueStoreGateway>().WriteAsync(catalogue, token);
        var read = await Start<ICatalogueStoreGateway>().ReadAsync(token);

        Assert.Equal(catalogue.Entries, read?.Entries);
        Assert.Equal(["acme-orders"], read!.Entries.Where(entry => entry.Divergences.Reading.Whole).Select(entry => entry.Api.Identity.Name.Value));
    }

    [Fact]
    public async Task The_divergences_counted_tell_whether_the_counts_and_the_decisions_were_all_read()
    {
        var token = TestContext.Current.CancellationToken;
        await Start<IReplicaTrafficCountsRepository>().SaveAsync(Counts(), token);
        var counts = new DivergenceCountsToldWhole(Start<TrafficRecords>(), DivergenceDecisionsBound.Default);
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
        Assert.Empty(await Start<IReplicaTrafficCountsRepository>().TeamSpacesAsync(TestContext.Current.CancellationToken));
        await WriteCountsNobodyReadsAsync();

        var read = await new DivergenceCountsToldWhole(Start<TrafficRecords>(), DivergenceDecisionsBound.Default)
            .ReadSinceAsync(PassedAt.AddDays(-7), TestContext.Current.CancellationToken);

        Assert.Empty(read.Apis);
        Assert.False(read.Whole);
    }

    public void Dispose()
    {
        starts.ForEach(start => start.Dispose());
        SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    private static CatalogueEntry Entry(string name) => new(new ServedApi(ApiIdentity.Of(name, "2.3.0"), ApiProtocol.Rest),
        new ApiImport(ApiOwner.Of([Payments]), new ImportDate(PassedAt.AddDays(-1))));

    private static ReplicaTrafficCounts Counts()
    {
        var (hour, refunds) = (new DateTimeOffset(2027, 1, 6, 9, 0, 0, TimeSpan.Zero), new OperationKey("POST /refunds"));
        return ReplicaTrafficCounts.Recall(Payments, new ReplicaId("replica-1"), new CountedReceptions(
            new CountedPeriod(new CountingSince(hour), hour.AddMinutes(10)),
            HourlyCounts.Of([KeyValuePair.Create(new ApiHour(AcmePayments, CountedHour.Of(hour)), ApiTrafficCounts.Of(
                [KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(refunds), new CallCount(3))]))])));
    }

    private TPort Start<TPort>() where TPort : notnull
    {
        starts.Add(new ServiceCollection().AddStateStorageModule(new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build()).BuildServiceProvider());
        return starts[^1].GetRequiredService<TPort>();
    }
}
