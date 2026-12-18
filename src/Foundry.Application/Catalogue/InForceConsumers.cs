using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The services seen calling each operation of the version in force of an API, in the traffic the last pass of the
/// projection kept for it (FR-303, NFR-02), as the « Changements » page and the notices to the consumers read them. Not a
/// use case: a read both share.
/// </summary>
internal static class InForceConsumers
{
    /// <summary>The services seen calling each operation of this version in force; none without it, or without traffic kept for it.</summary>
    internal static async Task<OperationConsumers> OfAsync(IKeptApiOperationsGateway operations, CatalogueEntry? inForce, CancellationToken cancellationToken) =>
        inForce is not null && await operations.TrafficOfAsync(inForce.Api.Identity, cancellationToken) is { } traffic
            ? traffic.Consumers()
            : OperationConsumers.None;
}
