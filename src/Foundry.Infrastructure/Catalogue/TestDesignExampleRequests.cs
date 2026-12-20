using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IExampleRequestsGateway"/> (FR-104, FR-105, EP-001-S08): asks Test design's published
/// <see cref="IDesignImportedExampleRequests"/> for the request of each example Microcks imported for a version of an API,
/// translated into the catalogue's own record; Microcks not answering is the catalogue's
/// <see cref="CatalogueMicrocksUnavailableException"/>. The composition of the two contexts lives here, never in a use case.
/// </summary>
internal sealed class TestDesignExampleRequests(IDesignImportedExampleRequests requests) : IExampleRequestsGateway
{
    public async ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return [.. (await requests.RequestsOfAsync(api, cancellationToken)).Select(request => new ImportedExampleRequest(
                request.Operation, request.Example, request.Method, request.Path, request.Query, request.Headers, request.Body)
            {
                Response = request.ResponseStatus.Length == 0 ? null : new ImportedExampleResponse(request.ResponseStatus, request.ResponseBody),
            })];
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }
}
