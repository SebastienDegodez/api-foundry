using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Implements <see cref="IDesignImportedExampleRequests"/> (FR-104, FR-105, EP-001-S08): the request of each example
/// Microcks imported for a version of an API, read through <see cref="IMicrocksExampleRequestsGateway"/>, its path resolved
/// with the path parameters of the example and its other parameters as its query string (<see cref="ExampleAddress"/>).
/// </summary>
public sealed class ImportedExampleRequestsOfDesign(IMicrocksExampleRequestsGateway microcks) : IDesignImportedExampleRequests
{
    public async ValueTask<IReadOnlyList<PublishedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        [.. (await microcks.RequestsOfAsync(api, cancellationToken)).Select(Published)];

    private static PublishedExampleRequest Published(MicrocksExampleRequest request)
    {
        var address = ExampleAddress.Of(request.Operation, request.Parameters);
        return new(request.Operation.Value, request.Example, ExampleAddress.MethodOf(request.Operation), address.Path, address.Query, request.Headers, request.Body);
    }
}
