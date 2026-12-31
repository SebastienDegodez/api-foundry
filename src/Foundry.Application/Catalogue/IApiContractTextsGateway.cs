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
    /// <see cref="CatalogueContractUnavailableException"/> when Microcks does not answer or its text cannot be read.
    /// </summary>
    ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The operations the text describes; none when it is no OpenAPI 3.x document or is beyond the bounds of its description.</summary>
    ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken);

    /// <summary>
    /// The operations Microcks serves for the Events API, each named by its direction then its channel, without field
    /// (EP-001-S24), and the text of its AsyncAPI contract; none when Microcks holds no such API. Refused with <see cref="CatalogueContractUnavailableException"/>
    /// when Microcks does not answer.
    /// </summary>
    ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>
    /// The queries and the mutations Microcks serves for the GraphQL API, each named by its verb then its name (<c>QUERY film</c>), with its
    /// schema, kept too when Microcks serves none of its operations; none when Microcks holds no such API, or for an adapter that reads none. Refused with
    /// <see cref="CatalogueContractUnavailableException"/> when Microcks does not answer.
    /// </summary>
    ValueTask<CatalogueOperationDescription?> GraphQlOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<CatalogueOperationDescription?>(null);

    /// <summary>
    /// The methods Microcks serves for the gRPC service, each by its name (<c>CreateRefund</c>), with its contract; none when Microcks holds no
    /// such service, or for an adapter that reads none. Refused with <see cref="CatalogueContractUnavailableException"/> when Microcks does not answer.
    /// </summary>
    ValueTask<CatalogueOperationDescription?> GrpcOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<CatalogueOperationDescription?>(null);
}
