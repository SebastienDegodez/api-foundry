using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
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

    private static KeptContracts Kept(FileApiOperationsStore store) => new(new CatalogueSources(), store);
}
