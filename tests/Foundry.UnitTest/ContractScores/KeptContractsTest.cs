using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.ContractScores;

public sealed class KeptContractsTest
{
    [Fact]
    public async Task No_contract_is_published_before_the_first_pass() =>
        Assert.Empty(await new KeptContracts(new CatalogueSources(), new FileApiOperationsStore("none")).ApisAsync(TestContext.Current.CancellationToken));
}
