using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignImportedExampleRequests"/> (FR-104, EP-001-S08): the requests of the examples
/// Microcks imported for an API version, read through <see cref="IMicrocksExampleRequestsGateway"/>, as plain records. No
/// entry point: the catalogue's adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class ImportedExampleRequestsOfDesign(IMicrocksExampleRequestsGateway microcks) : IDesignImportedExampleRequests
{
    public ValueTask<IReadOnlyList<PublishedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        microcks.RequestsOfAsync(api, cancellationToken);
}
