using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.StateStorage;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The suite of the catalogue, the traffic counts and the divergence decisions (<see cref="CatalogueStoresContractTests"/>,
/// linked from Foundry.UnitTest, #618 AC-05, design D8) on a PostgreSQL database of its own for each test, a copy of the one
/// whose schema Atlas applied from the chart's schema project. Beside it, what only a database shared by several replicas can
/// show: the rows land in the database and no file is written, two replicas recording a divergence decision that only one
/// may take keep one (design D4), and a pass of the projection held on one replica makes another skip its own (design D5).
/// </summary>
public sealed class PostgresCatalogueStoresTests(PostgresServer postgres) : CatalogueStoresContractTests, IClassFixture<PostgresServer>, IAsyncLifetime
{
    /// <summary>The rounds of a race between two replicas: enough that their transactions overlap.</summary>
    private const int Rounds = 30;

    private string database = "";
    private string secret = "";

    public async ValueTask InitializeAsync()
    {
        database = await postgres.AppliedDatabaseAsync();
        secret = postgres.SecretOf(database);
    }

    /// <summary>Closes the connections the starts of the test left in their pools, so that the server never runs out of them.</summary>
    public async ValueTask DisposeAsync() =>
        await postgres.ExecuteAsync("foundry", "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = '" + database + "'");

    protected override Dictionary<string, string?> Settings() => new()
    {
        ["foundry:storage:mode"] = "postgresql",
        ["foundry:storage:postgresql:connection-path"] = secret,
        ["foundry:decisions:directory"] = DecisionsDirectory,
    };

    [Fact]
    public async Task In_postgresql_mode_the_catalogue_its_projection_the_counts_and_the_divergences_keep_their_rows_in_the_database_and_write_no_file()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();

        Assert.True(await stores.Projection.AloneAsync(stopping => stores.Catalogue.WriteAsync(Catalogue(PassedAt, "acme-payments"), stopping), token));
        await stores.Operations.WriteAsync(ApiIdentity.Of("acme-payments", "2.3.0"), new CatalogueOperationDescription([]), NoCount, [], token);
        await stores.Counts.SaveAsync(Counts(Payments, "replica-1", 3), token);
        await stores.Sums.WriteAsync(Payments, Sum(3), token);
        Assert.True(await stores.Divergences.RecordAsync(Payments, Decided("status", DivergenceChoice.ContractOutdated, PassedAt), 10, _ => true, token));

        // One row in each table: catalogue, api_operations, replica_traffic_counts, summed_traffic_counts, divergence_decisions.
        Assert.Equal("1,1,1,1,1", await postgres.ExecuteAsync(database,
            "SELECT concat_ws(',', (SELECT count(*) FROM catalogue), (SELECT count(*) FROM api_operations), (SELECT count(*) FROM replica_traffic_counts), "
            + "(SELECT count(*) FROM summed_traffic_counts), (SELECT count(*) FROM divergence_decisions))"));
        Assert.False(Directory.Exists(DecisionsDirectory), "the catalogue, its projection lock, the counts and the divergences are kept in the database");
    }

    [Fact]
    public async Task In_postgresql_mode_the_channels_of_an_Events_API_are_kept_beside_its_operations_and_none_when_they_were_not_read()
    {
        var token = TestContext.Current.CancellationToken;
        var operations = Start().Operations;
        var channels = Assert.IsAssignableFrom<IKeptEventChannelsGateway>(operations);
        var orders = ApiIdentity.Of("orders-events", "1.0.0");
        var kept = new CatalogueChannels(true, [new CatalogueChannel("SUBSCRIBE orders", "sends", "orders", [], []) { Servers = ["a"] }], [new CatalogueServer("a", "a.test", "kafka")])
        {
            Mocks = new CatalogueEventMocks(true, [3], [new CatalogueEventBroker("KAFKA", "kafka.test")], [new CatalogueEventMock("SUBSCRIBE orders", 3, ["KAFKA"], ["orders"], [new CatalogueEventExample("a", [], "{}")])]),
        };

        await operations.WriteAsync(orders, new CatalogueOperationDescription([]) { Channels = kept }, NoCount, [], token);
        Assert.Equivalent(kept, await channels.ChannelsOfAsync(orders, token), strict: true);

        await operations.WriteAsync(orders, new CatalogueOperationDescription([]), NoCount, [], token);
        Assert.Null(await channels.ChannelsOfAsync(orders, token));
    }

    [Fact]
    public async Task In_postgresql_mode_the_schema_of_a_GraphQL_API_is_kept_beside_its_operations_and_none_when_it_was_not_read()
    {
        var token = TestContext.Current.CancellationToken;
        var operations = Start().Operations;
        var schemas = Assert.IsAssignableFrom<IKeptGraphQlGateway>(operations);
        var films = ApiIdentity.Of("films-graph", "1.0.0");
        var kept = new CatalogueGraphQl(true, [new CatalogueGraphQlRoot("QUERY", "Query")], [new CatalogueGraphQlType("Query", "object") { Fields = [new CatalogueGraphQlField("film", "String!") { Deprecation = string.Empty }] }])
        {
            Mocks = [new CatalogueGraphQlMock("QUERY film", "arguments", [new CatalogueGraphQlExample("un film", "{ film }", "{}", "another") { Variables = "{}", Given = "un autre" }]) { LeftOut = 1 }],
        };

        await operations.WriteAsync(films, new CatalogueOperationDescription([]) { GraphQlSchemaHeld = true, GraphQl = kept }, NoCount, [], token);
        Assert.Equivalent(kept, await schemas.GraphQlOfAsync(films, token), strict: true);
        Assert.Equal((true, null), ((await operations.ReadAsync(films, token))!.GraphQlSchemaHeld, (await operations.ReadAsync(films, token))!.GraphQl));

        await operations.WriteAsync(films, new CatalogueOperationDescription([]), NoCount, [], token);
        Assert.Null(await schemas.GraphQlOfAsync(films, token));
    }

    [Fact]
    public async Task In_postgresql_mode_the_contract_of_a_gRPC_service_is_kept_beside_its_methods_and_none_when_it_was_not_read()
    {
        var token = TestContext.Current.CancellationToken;
        var operations = Start().Operations;
        var contracts = Assert.IsAssignableFrom<IKeptGrpcGateway>(operations);
        var refunds = ApiIdentity.Of("acme.payments.v1.RefundService", "v1");
        var kept = new CatalogueGrpc(true, [new("CreateRefund", ".a.Request", ".a.Reply")], [new(".a.Request", [new("payment_id", 1, "string", "singular")])], [])
        {
            Imports = ["acme/common/v1/money.proto"],
            Mocks = [new CatalogueGrpcMock("CreateRefund", "fields", [new CatalogueGrpcExample("a refund", "{}", "lost", "another") { Error = "NOT_FOUND", Given = "another refund" }]) { Compared = ["id"], LeftOut = 1 }],
        };

        await operations.WriteAsync(refunds, new CatalogueOperationDescription([]) { GrpcProtoHeld = true, Grpc = kept }, NoCount, [], token);
        Assert.Equivalent(kept, await contracts.GrpcOfAsync(refunds, token), strict: true);
        Assert.Equal((true, null), ((await operations.ReadAsync(refunds, token))!.GrpcProtoHeld, (await operations.ReadAsync(refunds, token))!.Grpc));

        await operations.WriteAsync(refunds, new CatalogueOperationDescription([]), NoCount, [], token);
        Assert.Null(await contracts.GrpcOfAsync(refunds, token));
    }

    [Fact]
    public async Task Two_replicas_recording_conflicting_divergence_decisions_keep_only_one()
    {
        var token = TestContext.Current.CancellationToken;
        var replicaA = Start().Divergences;
        var replicaB = Start().Divergences;
        foreach (var round in Enumerable.Range(1, Rounds))
        {
            var team = new TeamSpaceId("team-" + round.ToString(CultureInfo.InvariantCulture));

            var kept = await Task.WhenAll(
                Task.Run(async () => await replicaA.RecordAsync(team, Decided("status", DivergenceChoice.ContractOutdated, PassedAt), 10, decided => decided.Count == 0, token), token),
                Task.Run(async () => await replicaB.RecordAsync(team, Decided("status", DivergenceChoice.ImplementationSuspect, PassedAt, "Malik"), 10, decided => decided.Count == 0, token), token));

            Assert.Single(kept, recorded => recorded);
            Assert.Single(await Start().Divergences.DecisionsAsync(team, 10, token));
        }
    }

    [Fact]
    public async Task A_pass_of_the_projection_running_on_one_replica_makes_another_replica_skip_its_own()
    {
        var token = TestContext.Current.CancellationToken;
        var replicaA = Start().Projection;
        var replicaB = Start().Projection;
        var running = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var first = replicaA.AloneAsync(async stopping =>
        {
            running.SetResult();
            await release.Task.WaitAsync(stopping);
        }, token);
        await running.Task.WaitAsync(token);

        var second = await replicaB.AloneAsync(_ => Task.CompletedTask, token);
        release.SetResult();

        Assert.False(second);
        Assert.True(await first);
        Assert.True(await replicaB.AloneAsync(_ => Task.CompletedTask, token));
    }
}
