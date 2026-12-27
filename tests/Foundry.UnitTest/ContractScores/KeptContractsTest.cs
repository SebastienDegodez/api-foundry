using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractScores;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.ContractScores;

public sealed class KeptContractsTest
{
    [Fact]
    public async Task No_contract_is_published_before_the_first_pass() =>
        Assert.Empty(await Kept(new FileApiOperationsStore("none")).ApisAsync(TestContext.Current.CancellationToken));

    [Fact]
    public async Task No_contract_is_published_while_no_pass_kept_its_text() =>
        Assert.Null(await Kept(new FileApiOperationsStore("none")).ContractOfAsync(ApiIdentity.Of("Claims API", "1.0"), TestContext.Current.CancellationToken));

    // Someone waits: Microcks slower than the patience of the page leaves the last score; a person who left stops the reading.
    [Fact]
    public async Task A_contract_that_takes_too_long_to_come_is_none_and_a_person_who_leaves_stops_waiting()
    {
        var told = new List<string>();
        using var left = new CancellationTokenSource();
        var imported = new CatalogueImportedContract(new Endless(), TimeProvider.System, TimeSpan.FromMilliseconds(20), told.Add);

        Assert.Null(await imported.OfAsync(new ApiName("Claims API"), [], TestContext.Current.CancellationToken));
        await left.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => imported.OfAsync(new ApiName("Claims API"), [], left.Token));
        Assert.StartsWith("The contract imported last was not read within", Assert.Single(told), StringComparison.Ordinal);
    }

    private static KeptContracts Kept(FileApiOperationsStore store) => new(new CatalogueSources(), store, store);

    private sealed class Endless : IServedContracts
    {
        public async Task<ServedContract?> OfAsync(ApiName api, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return null;
        }
    }
}
