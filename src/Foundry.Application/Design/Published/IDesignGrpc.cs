using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design: the methods Microcks serves for a gRPC service, and the contract it holds of it, as Microcks holds
/// them. Implemented by GrpcOfDesign. Refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.
/// </summary>
public interface IDesignGrpc
{
    /// <summary>None when Microcks holds no such gRPC service.</summary>
    ValueTask<PublishedGrpcService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>
    /// The examples of each method, and how its mock chooses among them, by the contract <see cref="ServiceOfAsync"/> gave
    /// (<see cref="PublishedGrpcService.Descriptor"/>), so that it is not asked twice; none when Microcks tells nothing of them.
    /// </summary>
    ValueTask<IReadOnlyList<GrpcMethodMock>?> MocksOfAsync(ApiIdentity api, string? descriptor, CancellationToken cancellationToken);
}
