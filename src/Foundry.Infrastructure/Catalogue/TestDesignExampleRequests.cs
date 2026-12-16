using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IExampleRequestsGateway"/> (FR-104, FR-105, EP-001-S08): the request of each example Microcks
/// imported for a version of an API, read through Test design's published API (<see cref="IDesignImportedExampleRequests"/>)
/// and translated into the catalogue's records; Microcks not answering is translated into
/// <see cref="CatalogueContractUnavailableException"/>, so that the catalogue catches only its own. The composition of the
/// two contexts lives here, never in a use case.
/// </summary>
internal sealed class TestDesignExampleRequests(IDesignImportedExampleRequests design) : IExampleRequestsGateway
{
    public async ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return [.. (await design.RequestsOfAsync(api, cancellationToken).ConfigureAwait(false)).Select(request =>
                new ImportedExampleRequest(request.Operation, request.Example, request.Method, request.Path, request.Query, request.Headers, request.Body))];
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
    }
}
