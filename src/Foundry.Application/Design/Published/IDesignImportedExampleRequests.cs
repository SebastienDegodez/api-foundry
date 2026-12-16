using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (FR-104, FR-105, EP-001-S08): the request of each example Microcks imported for
/// a version of an API, as plain records, none when Microcks holds none. Implemented by
/// <see cref="ImportedExampleRequestsOfDesign"/>.
/// </summary>
public interface IDesignImportedExampleRequests
{
    /// <summary>Refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<PublishedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
