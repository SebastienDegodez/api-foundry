using Foundry.Application.ImportedApis;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ImportedApis;

/// <summary>The contract of an API Microcks imported is read unchanged (E1.1); Microcks holding no such API is refused.</summary>
public sealed class RetrieveImportedContractUseCaseTests
{
    private static readonly ApiIdentity Order = ApiIdentity.Of("Order API", "1.3");

    [Fact]
    public void The_contract_is_the_document_Microcks_holds()
    {
        var document = new ContractDocument("order-api-1.3.yaml", "openapi: 3.0.3\n");

        var read = new RetrieveImportedContractUseCase(new Microcks(Order, document)).Retrieve(Order);

        Assert.Same(document, read);
    }

    [Fact]
    public void An_API_Microcks_does_not_hold_is_refused_with_its_identity()
    {
        var refusal = Assert.Throws<ImportedApiNotFoundException>(() => new RetrieveImportedContractUseCase(new Microcks(Order, null)).Retrieve(ApiIdentity.Of("Other API", "1.0")));

        Assert.Equal(ApiIdentity.Of("Other API", "1.0"), refusal.Api);
    }

    [Fact]
    public void A_Microcks_that_does_not_answer_is_not_hidden()
    {
        Assert.Throws<MicrocksUnavailableException>(() => new RetrieveImportedContractUseCase(new Unavailable()).Retrieve(Order));
    }

    private sealed class Microcks(ApiIdentity held, ContractDocument? document) : IMicrocksContractsGateway
    {
        public IReadOnlyList<ImportedApi> ImportedApis() => [];

        public ContractDocument? ContractOf(ApiIdentity api) => api == held ? document : null;
    }

    private sealed class Unavailable : IMicrocksContractsGateway
    {
        public IReadOnlyList<ImportedApi> ImportedApis() => throw new MicrocksUnavailableException();

        public ContractDocument? ContractOf(ApiIdentity api) => throw new MicrocksUnavailableException();
    }
}
