using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>The operations kept per API, counting the readings.</summary>
internal sealed class CountedOperations : IApiOperationsStoreGateway
{
    private readonly Dictionary<ApiIdentity, CatalogueOperationDescription> kept = [];

    public int Reads { get; private set; }

    public Task WriteAsync(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, IReadOnlyList<ImportedExampleRequest> requests, CancellationToken cancellationToken)
    {
        kept[api] = operations;
        return Task.CompletedTask;
    }

    public Task KeepUndescribedAsync(ApiIdentity api, string text, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        Reads++;
        return Task.FromResult(kept.GetValueOrDefault(api));
    }

    public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<OperationsTraffic?>(null);

    public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

    public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
}
