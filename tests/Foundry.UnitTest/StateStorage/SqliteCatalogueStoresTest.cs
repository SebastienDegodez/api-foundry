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
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// What the SQLite adapters of the catalogue, the traffic counts and the divergence decisions do beyond the suite both
/// modes play (#617): a row no version of Foundry wrote reads as absent and is told; the catalogue read stays in memory
/// until a pass writes another one, and a document it cannot read is never kept; every argument is required.
/// </summary>
public sealed class SqliteCatalogueStoresTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sqlite-catalogue-").FullName;
    private readonly List<string> skipped = [];
    private readonly SqliteStateDatabase database;
    private readonly string path;

    public SqliteCatalogueStoresTest()
    {
        path = SqliteSchema.AppliedIn(folder);
        database = new SqliteStateDatabase(path);
    }

    [Fact]
    public async Task Unreadable_rows_read_as_absent_and_are_told()
    {
        SqliteSchema.Execute(path,
            "INSERT INTO catalogue (id, generation, document) VALUES (1, 1, 'not json');"
            + "INSERT INTO api_operations (api, version, document) VALUES ('acme-payments', '2.3.0', '{\"name\":\"acme-payments\"}');"
            + "INSERT INTO replica_traffic_counts (team_space, replica, document) VALUES ('payments-team', 'replica-1', "
            + "'{\"replica\":\"../replica-2\",\"since\":\"2027-01-06T09:00:00Z\",\"last\":\"2027-01-06T09:10:00Z\",\"hours\":[]}');"
            + "INSERT INTO summed_traffic_counts (team_space, document) VALUES ('payments-team', '{ not json');"
            + "INSERT INTO divergence_decisions (team_space, api, version, operation, part, location, field, rule, choice, decider, decided_at) "
            + "VALUES ('payments-team', 'acme-payments', '2.3.0', 'POST /refunds', 'request', 'body', '[\"note\"]', 'a-later-rule', 'rule-ignored', 'Inès', '2027-01-06T10:00:00Z'),"
            + "('payments-team', 'acme-payments', '2.3.0', 'POST /refunds', 'request', 'body', 'not json', 'field-not-declared', 'rule-ignored', 'Inès', '2027-01-06T10:00:00Z');");

        Assert.Null(await new SqliteCatalogueStore(database, skipped.Add).ReadAsync(TestContext.Current.CancellationToken));
        Assert.Null(await new SqliteApiOperationsStore(database, skipped.Add).ReadAsync(AcmePayments, TestContext.Current.CancellationToken));
        Assert.Null(await new SqliteReplicaTrafficCounts(database, skipped.Add).FindAsync(Payments, new ReplicaId("replica-1"), TestContext.Current.CancellationToken));
        Assert.Empty(await new SqliteReplicaTrafficCounts(database, skipped.Add).AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await new SqliteSummedTrafficCounts(database, skipped.Add).ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await new SqliteDivergenceDecisionJournal(database, skipped.Add).DecisionsAsync(Payments, 10, TestContext.Current.CancellationToken));
        Assert.Equal(7, skipped.Count);
    }

    [Fact]
    public async Task A_document_that_cannot_be_read_hides_no_consumer_it_leaves_them_all_unknown()
    {
        SqliteSchema.Execute(path, "INSERT INTO api_operations (api, version, document) VALUES ('acme-orders', '2.3.0', '{}'), ('acme-payments', '2.3.0', '{ not json');");

        var store = new SqliteApiOperationsStore(database, skipped.Add);
        var (orders, payments) = (new ApiName("acme-orders"), new ApiName("acme-payments"));
        Assert.Null(await store.ConsumersAsync([orders, payments], TestContext.Current.CancellationToken));
        Assert.Null(await store.ConsumersAsync([orders, payments], TestContext.Current.CancellationToken));
        Assert.Contains("acme-payments", Assert.Single(skipped), StringComparison.Ordinal);
        Assert.Empty((await store.ConsumersAsync([orders], TestContext.Current.CancellationToken))!);
    }

    [Fact]
    public async Task The_catalogue_read_stays_in_memory_until_a_pass_writes_another_one()
    {
        var store = new SqliteCatalogueStore(database, skipped.Add);
        await store.WriteAsync(Catalogue(new DateTimeOffset(2027, 1, 6, 10, 30, 0, TimeSpan.Zero)), TestContext.Current.CancellationToken);

        var first = await store.ReadAsync(TestContext.Current.CancellationToken);
        Assert.Same(first, await store.ReadAsync(TestContext.Current.CancellationToken));

        await store.WriteAsync(Catalogue(new DateTimeOffset(2027, 1, 6, 10, 40, 0, TimeSpan.Zero)), TestContext.Current.CancellationToken);

        Assert.Equal(new DateTimeOffset(2027, 1, 6, 10, 40, 0, TimeSpan.Zero), (await store.ReadAsync(TestContext.Current.CancellationToken))?.ProjectedAt);
    }

    [Fact]
    public async Task A_catalogue_it_cannot_read_is_never_kept_and_the_next_pass_is_read()
    {
        var store = new SqliteCatalogueStore(database, skipped.Add);
        SqliteSchema.Execute(path, "INSERT INTO catalogue (id, generation, document) VALUES (1, 1, 'not json')");
        Assert.Null(await store.ReadAsync(TestContext.Current.CancellationToken));
        Assert.Null(await store.ReadAsync(TestContext.Current.CancellationToken));

        await store.WriteAsync(Catalogue(new DateTimeOffset(2027, 1, 6, 10, 30, 0, TimeSpan.Zero)), TestContext.Current.CancellationToken);

        Assert.NotNull(await store.ReadAsync(TestContext.Current.CancellationToken));
        Assert.Equal(2, skipped.Count);
    }

    [Fact]
    public async Task The_operations_of_another_name_kept_under_that_name_count_as_none()
    {
        SqliteSchema.Execute(path, "INSERT INTO api_operations (api, version, document) VALUES ('acme-payments', '2.3.0', "
            + "'{\"name\":\"acme-orders\",\"version\":\"2.3.0\",\"operations\":{\"operations\":[]}}')");

        Assert.Null(await new SqliteApiOperationsStore(database, skipped.Add).ReadAsync(AcmePayments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Every_argument_is_required()
    {
        var counts = new SqliteReplicaTrafficCounts(database);
        var sums = new SqliteSummedTrafficCounts(database);
        var journal = new SqliteDivergenceDecisionJournal(database);
        var operations = new SqliteApiOperationsStore(database);

        Assert.Throws<ArgumentNullException>("database", () => new SqliteCatalogueStore(null!));
        Assert.Throws<ArgumentNullException>("database", () => new SqliteApiOperationsStore(null!));
        Assert.Throws<ArgumentNullException>("database", () => new SqliteReplicaTrafficCounts(null!));
        Assert.Throws<ArgumentNullException>("database", () => new SqliteSummedTrafficCounts(null!));
        Assert.Throws<ArgumentNullException>("database", () => new SqliteDivergenceDecisionJournal(null!));
        await Assert.ThrowsAsync<ArgumentNullException>("catalogue", () => new SqliteCatalogueStore(database).WriteAsync(null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("api", () => operations.WriteAsync(null!, new CatalogueOperationDescription([]), new OperationsTraffic(DateTimeOffset.UnixEpoch, []), [], TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("operations", () => operations.WriteAsync(AcmePayments, null!, new OperationsTraffic(DateTimeOffset.UnixEpoch, []), [], TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("api", () => operations.ReadAsync(null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("teamSpaceId", async () => await counts.FindAsync(null!, new ReplicaId("replica-1"), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("replica", async () => await counts.FindAsync(Payments, null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("teamSpaceId", async () => await counts.AllInAsync(null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("counts", async () => await counts.SaveAsync(null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("counts", async () => await counts.RemoveAsync(null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("teamSpaceId", async () => await sums.ReadAsync(null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("teamSpaceId", async () => await sums.WriteAsync(null!, SummedTrafficCounts.Of(DateTimeOffset.UnixEpoch, RetentionPeriod.OfDays(7), TrafficSum.None()), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("counts", async () => await sums.WriteAsync(Payments, null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("teamSpaceId", async () => await journal.DecisionsAsync(null!, 10, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("teamSpaceId", async () => await journal.RecordAsync(null!, Decided(), 10, _ => true, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("decided", async () => await journal.RecordAsync(Payments, null!, 10, _ => true, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("admits", async () => await journal.RecordAsync(Payments, Decided(), 10, null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>("pass", () => CatalogueProjectionLock.OneReplica().AloneAsync(null!, TestContext.Current.CancellationToken));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task The_replica_counts_saved_and_removed_asynchronously_are_read_back()
    {
        var token = TestContext.Current.CancellationToken;
        var counts = new SqliteReplicaTrafficCounts(database, skipped.Add);
        await counts.SaveAsync(ReplicaCounts("replica-1"), token);
        await counts.SaveAsync(ReplicaCounts("replica-2"), token);

        Assert.NotNull(await counts.FindAsync(Payments, new ReplicaId("replica-1"), token));
        Assert.Equal(2, (await counts.AllInAsync(Payments, token)).Count);
        Assert.Equal([Payments], await counts.TeamSpacesAsync(token));

        await counts.RemoveAsync(ReplicaCounts("replica-1"), token);

        Assert.Null(await counts.FindAsync(Payments, new ReplicaId("replica-1"), token));
        Assert.Single(await counts.AllInAsync(Payments, token));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task The_sum_written_asynchronously_is_read_back_and_an_unreadable_one_counts_as_none()
    {
        var token = TestContext.Current.CancellationToken;
        var sums = new SqliteSummedTrafficCounts(database, skipped.Add);
        var sum = SummedTrafficCounts.Of(DateTimeOffset.UnixEpoch, RetentionPeriod.OfDays(7), TrafficSum.None());

        await sums.WriteAsync(Payments, sum, token);
        Assert.Equal(sum, await sums.ReadAsync(Payments, token));

        SqliteSchema.Execute(path, "UPDATE summed_traffic_counts SET document = 'not json' WHERE team_space = 'payments-team'");
        Assert.Null(await sums.ReadAsync(Payments, token));
        Assert.Single(skipped);
    }

    [Fact]
    public async Task The_divergence_decisions_kept_asynchronously_are_read_back_and_a_refused_one_is_not_kept()
    {
        var token = TestContext.Current.CancellationToken;
        var journal = new SqliteDivergenceDecisionJournal(database, skipped.Add);

        Assert.True(await journal.RecordAsync(Payments, Decided(), 10, _ => true, token));
        Assert.False(await journal.RecordAsync(Payments, Decided(), 10, _ => false, token));

        Assert.Single(await journal.DecisionsAsync(Payments, 10, token));
        Assert.Empty(await journal.DecisionsAsync(new TeamSpaceId("claims-team"), 10, token));
    }

    [Fact]
    public async Task The_path_decisions_kept_asynchronously_are_read_back_in_their_order()
    {
        var token = TestContext.Current.CancellationToken;
        var journal = new SqlitePathDecisionJournal(database, skipped.Add);
        var confirmed = new PathPatternDecided(
            new PathConfirmation(PathPattern.Parse("/carts/{cartId}", NamingOrigin.Person())),
            new PathDecisionStamp(new Decider("karim"), DateTimeOffset.UnixEpoch));

        await journal.RecordAsync(Payments, confirmed, token);

        Assert.Single(await journal.DecisionsAsync(Payments, token));
        Assert.Empty(await journal.DecisionsAsync(new TeamSpaceId("claims-team"), token));
    }

    private static ReplicaTrafficCounts ReplicaCounts(string replica) => ReplicaTrafficCounts.Recall(
        Payments,
        new ReplicaId(replica),
        new CountedReceptions(new CountedPeriod(new CountingSince(DateTimeOffset.UnixEpoch), DateTimeOffset.UnixEpoch), HourlyCounts.Of([])));

    private static InternalCatalogue Catalogue(DateTimeOffset projectedAt) => InternalCatalogue.Of(
        [new CatalogueEntry(new ServedApi(AcmePayments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Payments]), new ImportDate(null)))], projectedAt);

    private static DivergenceDecided Decided() => new(
        new DivergenceVerdict(
            new DivergenceSubject(AcmePayments, new DivergencePoint(new OperationKey("POST /refunds"),
                new DivergenceKey(new DivergencePlace("request", new DivergenceField(DivergenceLocation.Body, new FieldPath(["note"]))), DivergenceRule.FieldNotDeclared))),
            DivergenceChoice.RuleIgnored),
        new DivergenceStamp(new Decider("Inès"), DateTimeOffset.UnixEpoch));
}
