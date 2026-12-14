using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: where the projection keeps the operations of each API of the catalogue, one document per API beside the internal
/// view, so that reading the catalogue never reads them, and where the page of an operation reads them (FR-103); the
/// portal never reads Microcks.
/// </summary>
public interface IApiOperationsStoreGateway
{
    /// <summary>Keeps the operations of this version of the API, in place of those kept before for the API.</summary>
    void Write(ApiIdentity api, ContractDescription operations);

    /// <summary>The operations kept for this version of the API; none when none were kept for this version.</summary>
    ContractDescription? Read(ApiIdentity api);
}
