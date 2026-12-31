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

    /// <summary>
    /// The examples Microcks holds of each method, and how its mock chooses among them, by this contract of the service (<see cref="PublishedGrpcService.Descriptor"/>),
    /// none when it holds none; none when it tells nothing of them.
    /// </summary>
    ValueTask<IReadOnlyList<GrpcMethodMock>?> GrpcMocksOfAsync(ApiIdentity api, string? descriptor, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<GrpcMethodMock>?>(null);
}
