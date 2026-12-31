using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The same texts and operations, and those of a GraphQL API: the operations Microcks serves, its schema and its examples, asked of the published query
/// of Test design, what the schema describes, asked of that of Contract governance.
/// </summary>
internal sealed class TextsWithGraphQl(IApiContractTextsGateway texts, IDesignGraphQl design, IContractGraphQl schemas) : IApiContractTextsGateway
{
    public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => texts.TextOfAsync(api, cancellationToken);

    public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => texts.OperationsAsync(content, cancellationToken);

    public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => texts.EventOperationsAsync(api, cancellationToken);

    /// <summary>Microcks not answering is the catalogue's <see cref="CatalogueContractUnavailableException"/>, for the schema as for the operations.</summary>
    public async ValueTask<CatalogueOperationDescription?> GraphQlOperationsAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            var served = await design.OperationsOfAsync(api, cancellationToken);
            var schema = (await design.SchemaOfAsync(api, cancellationToken))?.Content;
            return served.Count == 0 && schema is null ? null : Held(served, schema, await design.MocksOfAsync(api, cancellationToken));
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueContractUnavailableException(unavailable);
        }
    }

    private CatalogueOperationDescription Held(IReadOnlyList<string> served, string? schema, IReadOnlyList<GraphQlOperationMock>? mocks) =>
        new([.. served.Select(key => new CatalogueOperation(key, null, null, []))])
        {
            GraphQlSchemaHeld = schema is not null,
            GraphQl = (schema is not null && schemas.Schema(schema) is { } read ? PublishedGraphQl.Of(read) : CatalogueGraphQl.Unreadable) with { Mocks = mocks is null ? null : PublishedGraphQlMocks.Of(mocks) },
        };
}
