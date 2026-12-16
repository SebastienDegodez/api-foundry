using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the requests of the examples Microcks imported for an API version, read only (FR-104, EP-001-S08); none when
/// Microcks holds no REST service of it; refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer.
/// </summary>
public interface IMicrocksExampleRequestsGateway
{
    ValueTask<IReadOnlyList<PublishedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
