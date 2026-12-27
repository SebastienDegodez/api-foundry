using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// What the contribution of Foundry and Microcks is counted from, kept by each adapter an instance may choose and read back by a
/// new start: of each operation, whether its mock answers and whether an example of it was reviewed, and of the catalogue,
/// whether every delivery was read. Linked into Foundry.IntegrationTest, where it plays against PostgreSQL too.
/// </summary>
public abstract class ContributionStoresContractTests : IDisposable
{
    private static readonly DateTimeOffset PassedAt = new(2027, 1, 6, 10, 30, 0, TimeSpan.Zero);
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");

    protected string Folder { get; } = Directory.CreateTempSubdirectory("foundry-contribution-stores-").FullName;

    protected string DecisionsDirectory => Path.Combine(Folder, "decisions");

    /// <summary>The settings of a start in this suite's mode.</summary>
    protected abstract Dictionary<string, string?> Settings();

    [Fact]
    public async Task What_the_mock_of_each_operation_answers_is_read_back_and_stays_unknown_when_it_was_never_told()
    {
        var token = TestContext.Current.CancellationToken;
        var described = new CatalogueOperationDescription(
        [
            new CatalogueOperation("POST /refunds", "refunds.create", null, []) { Mocked = true, Reviewed = false },
            new CatalogueOperation("GET /refunds", null, null, []),
        ]);

        await Start<IApiOperationsStoreGateway>().WriteAsync(AcmePayments, described, new OperationsTraffic(PassedAt, []), [], token);
        var read = await Start<IApiOperationsStoreGateway>().ReadAsync(AcmePayments, token);

        Assert.Equal(JsonSerializer.Serialize(described), JsonSerializer.Serialize(read));
        Assert.Equal([(true, false), (null, null)], read!.Operations.Select(operation => (operation.Mocked, operation.Reviewed)));
    }

    [Fact]
    public async Task The_examples_of_an_API_read_in_part_are_read_back_so_and_those_of_the_others_whole()
    {
        var token = TestContext.Current.CancellationToken;
        var catalogue = InternalCatalogue.Of([Entry("acme-payments").ExaminedAs(ApiExamples.None with { ReadWhole = false }), Entry("geo-referential")], PassedAt);

        await Start<ICatalogueStoreGateway>().WriteAsync(catalogue, token);
        var read = await Start<ICatalogueStoreGateway>().ReadAsync(token);

        Assert.Equal(catalogue.Entries, read?.Entries);
        Assert.Equal([false, true], read!.Entries.Select(entry => entry.Examples.ReadWhole));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    private static CatalogueEntry Entry(string name) => new(new ServedApi(ApiIdentity.Of(name, "2.3.0"), ApiProtocol.Rest),
        new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(PassedAt.AddDays(-1))));

    private TPort Start<TPort>() where TPort : notnull =>
        new ServiceCollection().AddStateStorageModule(new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build()).BuildServiceProvider().GetRequiredService<TPort>();
}
