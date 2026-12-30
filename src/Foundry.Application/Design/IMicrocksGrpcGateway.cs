using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « What does Microcks serve for this gRPC service, and by which contract? » (FR-101, FR-103). Reads only. Refuses with
/// <c>MicrocksUnavailableException</c> when Microcks does not answer.
/// </summary>
public interface IMicrocksGrpcGateway
{
    /// <summary>None when Microcks holds no such gRPC service.</summary>
    ValueTask<PublishedGrpcService?> GrpcServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
