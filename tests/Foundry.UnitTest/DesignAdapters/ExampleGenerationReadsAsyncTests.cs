using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>The asynchronous contract read of the example generation reads is the read of the reader it holds, and decides nothing.</summary>
public sealed class ExampleGenerationReadsAsyncTests
{
    [Fact]
    public async Task The_async_contract_read_is_the_read_of_the_reader_held()
    {
        var reads = new ExampleGenerationReads(null!, new OpenApiContractReader(), null!, null!, AlgorithmCatalog.Of([]));
        var document = Contracts.Document("reference/delivery-checks/api-pastry-2.0.yaml");

        var read = await reads.ReadAsync(document, TestContext.Current.CancellationToken);

        Assert.Equal(ApiIdentity.Of("API Pastry", "2.0"), read.Api);
    }
}
