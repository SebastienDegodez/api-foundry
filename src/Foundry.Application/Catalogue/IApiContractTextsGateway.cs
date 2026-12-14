using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the contract of an API of the catalogue as Test design and Contract governance publish it (FR-103), the text
/// Microcks holds for it and the operations a text describes. Owned by the projection of the operations, so that no use
/// case calls the use case of another context: the adapter does.
/// </summary>
public interface IApiContractTextsGateway
{
    /// <summary>
    /// The text of the contract Microcks holds for the API; none when it holds none. Refused with
    /// <see cref="MicrocksUnavailableException"/> when Microcks does not answer.
    /// </summary>
    ImportedContractText? TextOf(ApiIdentity api);

    /// <summary>The operations the text describes; none when it is no OpenAPI 3.x document or is beyond the bounds of its description.</summary>
    CatalogueOperationDescription? Operations(string content);

    /// <summary>The async twin of <see cref="TextOf"/>; by the sync answer, which the adapter keeps pure.</summary>
    ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Operations"/>; by the sync answer, which the adapter keeps pure.</summary>
    ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken);
}
