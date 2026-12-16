using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the requests of the examples Microcks imported for a version of an API (EP-001-S08), read only, from the messages
/// of its REST service.
/// </summary>
public interface IMicrocksExampleRequestsGateway
{
    /// <summary>
    /// The request of each example Microcks imported for this version of the API; none when it holds no REST service of
    /// it. Refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer.
    /// </summary>
    ValueTask<IReadOnlyList<ImportedExampleMessage>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
