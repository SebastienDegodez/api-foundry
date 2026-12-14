using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the operations of each API of the catalogue the last pass of the projection kept, and the traffic counted of them (FR-103).</summary>
public interface IKeptApiOperationsGateway
{
    /// <summary>The operations kept for this version of the API; none when none were kept for this version.</summary>
    Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>
    /// The traffic counted of the operations kept for this version of the API; none when none were kept for this version,
    /// or when they were kept before the counts were (EP-001-S11).
    /// </summary>
    Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
