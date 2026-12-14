using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Shared.Contract;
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
    public void Unreadable_rows_read_as_absent_and_are_told()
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

        Assert.Null(new SqliteCatalogueStore(database, skipped.Add).Read());
        Assert.Null(new SqliteApiOperationsStore(database, skipped.Add).Read(AcmePayments));
        Assert.Null(new SqliteReplicaTrafficCounts(database, skipped.Add).Find(Payments, new ReplicaId("replica-1")));
        Assert.Empty(new SqliteReplicaTrafficCounts(database, skipped.Add).AllIn(Payments));
        Assert.Null(new SqliteSummedTrafficCounts(database, skipped.Add).Read(Payments));
        Assert.Empty(new SqliteDivergenceDecisionJournal(database, skipped.Add).Decisions(Payments, 10));
        Assert.Equal(7, skipped.Count);
    }

    [Fact]
    public void The_catalogue_read_stays_in_memory_until_a_pass_writes_another_one()
    {
        var store = new SqliteCatalogueStore(database, skipped.Add);
        store.Write(Catalogue(new DateTimeOffset(2027, 1, 6, 10, 30, 0, TimeSpan.Zero)));

        var first = store.Read();
        Assert.Same(first, store.Read());

        store.Write(Catalogue(new DateTimeOffset(2027, 1, 6, 10, 40, 0, TimeSpan.Zero)));

        Assert.Equal(new DateTimeOffset(2027, 1, 6, 10, 40, 0, TimeSpan.Zero), store.Read()?.ProjectedAt);
    }

    [Fact]
    public void A_catalogue_it_cannot_read_is_never_kept_and_the_next_pass_is_read()
    {
        var store = new SqliteCatalogueStore(database, skipped.Add);
        SqliteSchema.Execute(path, "INSERT INTO catalogue (id, generation, document) VALUES (1, 1, 'not json')");
        Assert.Null(store.Read());
        Assert.Null(store.Read());

        store.Write(Catalogue(new DateTimeOffset(2027, 1, 6, 10, 30, 0, TimeSpan.Zero)));

        Assert.NotNull(store.Read());
        Assert.Equal(2, skipped.Count);
    }

    [Fact]
    public void The_operations_of_another_name_kept_under_that_name_count_as_none()
    {
        SqliteSchema.Execute(path, "INSERT INTO api_operations (api, version, document) VALUES ('acme-payments', '2.3.0', "
            + "'{\"name\":\"acme-orders\",\"version\":\"2.3.0\",\"operations\":{\"operations\":[]}}')");

        Assert.Null(new SqliteApiOperationsStore(database, skipped.Add).Read(AcmePayments));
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
        Assert.Throws<ArgumentNullException>("catalogue", () => new SqliteCatalogueStore(database).Write(null!));
        Assert.Throws<ArgumentNullException>("api", () => operations.Write(null!, new CatalogueOperationDescription([]), new OperationsTraffic(DateTimeOffset.UnixEpoch, [])));
        Assert.Throws<ArgumentNullException>("operations", () => operations.Write(AcmePayments, null!, new OperationsTraffic(DateTimeOffset.UnixEpoch, [])));
        Assert.Throws<ArgumentNullException>("api", () => operations.Read(null!));
        Assert.Throws<ArgumentNullException>("teamSpaceId", () => counts.Find(null!, new ReplicaId("replica-1")));
        Assert.Throws<ArgumentNullException>("replica", () => counts.Find(Payments, null!));
        Assert.Throws<ArgumentNullException>("teamSpaceId", () => counts.AllIn(null!));
        Assert.Throws<ArgumentNullException>("counts", () => counts.Save(null!));
        Assert.Throws<ArgumentNullException>("counts", () => counts.Remove(null!));
        Assert.Throws<ArgumentNullException>("teamSpaceId", () => sums.Read(null!));
        Assert.Throws<ArgumentNullException>("teamSpaceId", () => sums.Write(null!, SummedTrafficCounts.Of(DateTimeOffset.UnixEpoch, RetentionPeriod.OfDays(7), TrafficSum.None())));
        Assert.Throws<ArgumentNullException>("counts", () => sums.Write(Payments, null!));
        Assert.Throws<ArgumentNullException>("teamSpaceId", () => journal.Decisions(null!, 10));
        Assert.Throws<ArgumentNullException>("teamSpaceId", () => journal.Record(null!, Decided(), 10, _ => true));
        Assert.Throws<ArgumentNullException>("decided", () => journal.Record(Payments, null!, 10, _ => true));
        Assert.Throws<ArgumentNullException>("admits", () => journal.Record(Payments, Decided(), 10, null!));
        Assert.Throws<ArgumentNullException>("pass", () => CatalogueProjectionLock.OneReplica().Alone(null!));
        await Assert.ThrowsAsync<ArgumentNullException>("pass", () => CatalogueProjectionLock.OneReplica().AloneAsync(null!, TestContext.Current.CancellationToken));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static InternalCatalogue Catalogue(DateTimeOffset projectedAt) => InternalCatalogue.Of(
        [new CatalogueEntry(new ServedApi(AcmePayments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Payments]), new ImportDate(null)))], projectedAt);

    private static DivergenceDecided Decided() => new(
        new DivergenceVerdict(
            new DivergenceSubject(AcmePayments, new DivergencePoint(new OperationKey("POST /refunds"),
                new DivergenceKey(new DivergencePlace("request", new DivergenceField(DivergenceLocation.Body, new FieldPath(["note"]))), DivergenceRule.FieldNotDeclared))),
            DivergenceChoice.RuleIgnored),
        new DivergenceStamp(new Decider("Inès"), DateTimeOffset.UnixEpoch));
}
