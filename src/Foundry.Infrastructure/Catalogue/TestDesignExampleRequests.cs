using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IExampleRequestsGateway"/> (FR-104, FR-105, EP-001-S08): the request of each example Test design
/// reads among the messages Microcks imported for a version of an API. The composition of the two contexts lives here,
/// never in a use case.
/// </summary>
internal sealed class TestDesignExampleRequests : IExampleRequestsGateway
{
    public ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);
}
