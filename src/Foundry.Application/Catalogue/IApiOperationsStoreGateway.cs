using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: where the projection keeps the operations of each API of the catalogue, one document per API beside the internal
/// view, with the traffic counted of them, so that reading the catalogue never reads them, and where the page of an
/// operation reads them (FR-103); the portal never reads Microcks.
/// </summary>
public interface IApiOperationsStoreGateway : IKeptApiOperationsGateway
{
    /// <summary>
    /// Keeps the operations of this version of the API and, apart, the fields of their responses, the traffic counted of them and the requests of its reviewed
    /// examples, in place of those kept before for the API (EP-001-S11, EP-001-S08).
    /// </summary>
    Task WriteAsync(
        ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, IReadOnlyList<ImportedExampleRequest> requests,
        CancellationToken cancellationToken);
}
