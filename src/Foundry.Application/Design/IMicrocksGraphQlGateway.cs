using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « What does Microcks serve for this GraphQL API, and by which schema? » (FR-101, FR-103). Reads only. Refuses with
/// <c>MicrocksUnavailableException</c> when Microcks does not answer.
/// </summary>
public interface IMicrocksGraphQlGateway
{
    /// <summary>Each query and mutation Microcks serves, by its verb then its name (<c>QUERY film</c>), in its order; none for an API that is no GraphQL one. Microcks serves no subscription.</summary>
    ValueTask<IReadOnlyList<string>> GraphQlOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The GraphQL schema Microcks imported the API from; none when it holds none.</summary>
    ValueTask<ContractDocument?> GraphQlSchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The examples Microcks holds of each operation, and how its mock chooses among them; none when it tells nothing of them.</summary>
    ValueTask<IReadOnlyList<GraphQlOperationMock>?> GraphQlMocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<GraphQlOperationMock>?>(null);
}
