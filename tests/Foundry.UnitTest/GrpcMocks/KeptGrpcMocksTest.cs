using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.GrpcMocks;

/// <summary>The examples a pass keeps beside the contract of a gRPC service: written, read back by each store, unknown in a document written before.</summary>
public sealed class KeptGrpcMocksTest : IDisposable
{
    private static readonly ApiIdentity Refunds = ApiIdentity.Of("acme.refunds.v2.RefundService", "v2");
    private static readonly OperationsTraffic NoTraffic = new(new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero), []);

    private static readonly CatalogueGrpc Kept = CatalogueGrpc.Unreadable with
    {
        Mocks =
        [
            new CatalogueGrpcMock("FindRefund", "fields", [
                new CatalogueGrpcExample("a", "{}", "perdu", "another") { Error = "NOT_FOUND", Given = "b" }, new CatalogueGrpcExample("b", "{}", "{}", "itself")]) { Compared = ["id"], LeftOut = 3 },
            new CatalogueGrpcMock("CancelRefund", "same", []),
        ],
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-kept-grpc-mock-").FullName;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(directory, recursive: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_store_gives_back_the_examples_it_wrote_and_none_with_the_operations(bool files)
    {
        var (store, contracts) = Store(files);
        await store.WriteAsync(Refunds, new CatalogueOperationDescription([]) { Grpc = Kept }, NoTraffic, [], Stop);

        Assert.Equivalent(Kept, await contracts.GrpcOfAsync(Refunds, Stop), strict: true);
        Assert.Null((await store.ReadAsync(Refunds, Stop))!.Grpc);

        await store.WriteAsync(Refunds, new CatalogueOperationDescription([]) { Grpc = CatalogueGrpc.Unreadable }, NoTraffic, [], Stop);
        Assert.Null((await contracts.GrpcOfAsync(Refunds, Stop))!.Mocks);
    }

    [Fact]
    public async Task The_examples_stand_after_what_an_older_version_reads_of_the_contract()
    {
        await new FileApiOperationsStore(directory).WriteAsync(Refunds, new CatalogueOperationDescription([]) { Grpc = Kept }, NoTraffic, [], Stop);

        var written = await File.ReadAllTextAsync(Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories).Single(), Stop);
        Assert.Contains(
            """"grpc":{"readable":false,"methods":[],"messages":[],"enumerations":[],"mocks":[{"method":"FindRefund","dispatch":"fields","examples":[{"name":"a","request":"{}","response":"perdu","answered":"another","error":"NOT_FOUND","given":"b"},{"name":"b","request":"{}","response":"{}","answered":"itself"}],"compared":["id"],"leftOut":3},{"method":"CancelRefund","dispatch":"same","examples":[]}]}"""",
            written, StringComparison.Ordinal);
    }

    private (IApiOperationsStoreGateway Store, IKeptGrpcGateway Contracts) Store(bool files)
    {
        if (files)
        {
            var kept = new FileApiOperationsStore(directory);
            return (kept, kept);
        }

        var rows = new SqliteApiOperationsStore(new SqliteStateDatabase(SqliteSchema.AppliedIn(directory)));
        return (rows, rows);
    }
}
