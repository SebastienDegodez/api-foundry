using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IExampleRequestsGateway"/> (FR-104, EP-001-S08): the requests of the examples Microcks imported for an
/// API, through the query Test design publishes of them. Skeleton of DISTILL: it answers none; DELIVER reads them.
/// </summary>
internal sealed class TestDesignExampleRequests : IExampleRequestsGateway
{
    public Task<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);
}
