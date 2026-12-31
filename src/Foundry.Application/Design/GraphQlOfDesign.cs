using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignGraphQl"/>, read through <see cref="IMicrocksGraphQlGateway"/>. No entry point: the catalogue's
/// adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class GraphQlOfDesign(IMicrocksGraphQlGateway microcks) : IDesignGraphQl
{
    public ValueTask<IReadOnlyList<string>> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        microcks.GraphQlOperationsOfAsync(api, cancellationToken);

    public async ValueTask<PublishedImportedContractText?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await microcks.GraphQlSchemaOfAsync(api, cancellationToken) is { } schema ? new PublishedImportedContractText(schema.Name, schema.Content) : null;

    public ValueTask<IReadOnlyList<GraphQlOperationMock>?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) => microcks.GraphQlMocksOfAsync(api, cancellationToken);
}
