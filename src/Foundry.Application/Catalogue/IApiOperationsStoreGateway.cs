using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: where the projection keeps the operations of each API of the catalogue, one document per API beside the internal
/// view, with the traffic counted of them, so that reading the catalogue never reads them, and where the page of an
/// operation reads them (FR-103); the
/// portal never reads Microcks.
/// </summary>
public interface IApiOperationsStoreGateway
{
    /// <summary>
    /// Keeps the operations of this version of the API and the traffic counted of them, in place of those kept before for
    /// the API (EP-001-S11).
    /// </summary>
    void Write(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic);

    /// <summary>The operations kept for this version of the API; none when none were kept for this version.</summary>
    CatalogueOperationDescription? Read(ApiIdentity api);

    /// <summary>
    /// The traffic counted of the operations kept for this version of the API; none when none were kept for this version,
    /// or when they were kept before the counts were (EP-001-S11).
    /// </summary>
    OperationsTraffic? TrafficOf(ApiIdentity api);

    /// <summary>The async twin of <see cref="Write"/>.</summary>
    Task WriteAsync(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Read"/>.</summary>
    Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="TrafficOf"/>.</summary>
    Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
