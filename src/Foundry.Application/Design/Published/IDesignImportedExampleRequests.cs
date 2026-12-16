using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (FR-104, EP-001-S08): the request of each example Microcks imported for this
/// version of an API, by operation and by name of example, as plain records; none when Microcks holds no REST service of
/// it. Implemented by <see cref="ImportedExampleRequestsOfDesign"/>.
/// </summary>
public interface IDesignImportedExampleRequests
{
    /// <summary>Refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<PublishedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
