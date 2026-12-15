using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.ApiChanges;

/// <summary>
/// The contract in force Test design publishes (FR-301): Microcks not answering is the catalogue's own refusal, which no
/// pass tolerates, as the contract it does not hold or holds as no OpenAPI one is the catalogue's tolerated one.
/// </summary>
public sealed class TestDesignImportedContractsTests
{
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.4.1");

    [Fact]
    public async Task Microcks_not_answering_is_the_catalogue_s_own_refusal_that_no_pass_tolerates()
    {
        var contracts = new TestDesignImportedContracts(new FailingTexts(new MicrocksUnavailableException()));

        var refusal = await Assert.ThrowsAsync<CatalogueMicrocksUnavailableException>(
            async () => await contracts.InForceAsync(Payments, TestContext.Current.CancellationToken));

        Assert.IsType<MicrocksUnavailableException>(refusal.InnerException);
    }

    [Fact]
    public async Task A_contract_Microcks_holds_as_no_OpenAPI_contract_is_the_catalogue_s_tolerated_refusal()
    {
        var contracts = new TestDesignImportedContracts(new FailingTexts(new ContractNotSupportedException("orders.yaml")));

        var refusal = await Assert.ThrowsAsync<CatalogueContractUnavailableException>(
            async () => await contracts.InForceAsync(Payments, TestContext.Current.CancellationToken));

        Assert.IsType<ContractNotSupportedException>(refusal.InnerException);
    }

    private sealed class FailingTexts(Exception failure) : IDesignImportedContractTexts
    {
        public ValueTask<PublishedImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => throw failure;
    }
}
