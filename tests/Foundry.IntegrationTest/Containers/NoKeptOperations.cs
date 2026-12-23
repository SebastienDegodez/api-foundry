using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Containers;

/// <summary>The operations of the last pass when a test reads the catalogue alone: none were kept, so no API says anything of itself.</summary>
internal sealed class NoKeptOperations : IKeptApiOperationsGateway
{
    public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<CatalogueOperationDescription?>(null);

    public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<OperationsTraffic?>(null);

    public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

    public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
}
