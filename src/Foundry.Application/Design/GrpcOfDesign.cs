using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignGrpc"/>, read through <see cref="IMicrocksGrpcGateway"/>. No entry point: the catalogue's
/// adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class GrpcOfDesign(IMicrocksGrpcGateway microcks) : IDesignGrpc
{
    public ValueTask<PublishedGrpcService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) => microcks.GrpcServiceOfAsync(api, cancellationToken);

    public ValueTask<IReadOnlyList<GrpcMethodMock>?> MocksOfAsync(ApiIdentity api, string? descriptor, CancellationToken cancellationToken) =>
        microcks.GrpcMocksOfAsync(api, descriptor, cancellationToken);
}
