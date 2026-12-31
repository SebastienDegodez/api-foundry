using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.GraphQlMocks;

/// <summary>The examples a pass keeps beside the schema of a GraphQL API: written, read back by each store, unknown in a document written before.</summary>
public sealed class KeptGraphQlMocksTest : IDisposable
{
    private static readonly ApiIdentity Films = ApiIdentity.Of("films-graph", "1.0.0");
    private static readonly OperationsTraffic NoTraffic = new(new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero), []);

    private static readonly CatalogueGraphQl Kept = CatalogueGraphQl.Unreadable with
    {
        Mocks =
        [
            new CatalogueGraphQlMock("QUERY film", "arguments", [
                new CatalogueGraphQlExample("a", "{ film }", "{}", "another") { Variables = "{}", OperationName = "one", Given = "b" }, new CatalogueGraphQlExample("b", "{ film }", "{}", "itself")]) { LeftOut = 3 },
            new CatalogueGraphQlMock("MUTATION add", "first", []),
        ],
    };

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-kept-graphql-mock-").FullName;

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
        var (store, schemas) = Store(files);
        await store.WriteAsync(Films, new CatalogueOperationDescription([]) { GraphQl = Kept }, NoTraffic, [], Stop);

        Assert.Equivalent(Kept, await schemas.GraphQlOfAsync(Films, Stop), strict: true);
        Assert.Null((await store.ReadAsync(Films, Stop))!.GraphQl);

        await store.WriteAsync(Films, new CatalogueOperationDescription([]) { GraphQl = CatalogueGraphQl.Unreadable }, NoTraffic, [], Stop);
        Assert.Null((await schemas.GraphQlOfAsync(Films, Stop))!.Mocks);
    }

    [Fact]
    public async Task The_examples_stand_after_what_an_older_version_reads_of_the_schema()
    {
        await new FileApiOperationsStore(directory).WriteAsync(Films, new CatalogueOperationDescription([]) { GraphQl = Kept }, NoTraffic, [], Stop);

        var written = await File.ReadAllTextAsync(Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories).Single(), Stop);
        Assert.Contains(
            """"graphQl":{"readable":false,"roots":[],"types":[],"mocks":[{"operation":"QUERY film","dispatch":"arguments","examples":[{"name":"a","query":"{ film }","response":"{}","answered":"another","variables":"{}","operationName":"one","given":"b"},{"name":"b","query":"{ film }","response":"{}","answered":"itself"}],"leftOut":3},{"operation":"MUTATION add","dispatch":"first","examples":[]}]}"""",
            written, StringComparison.Ordinal);
    }

    private (IApiOperationsStoreGateway Store, IKeptGraphQlGateway Schemas) Store(bool files)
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
