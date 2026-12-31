using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ListGraphQlOperationsQuery"/> (FR-101): the queries and the modifications of a GraphQL API as the last pass kept
/// them, never read in Microcks, each with what its schema says of it. Refused as the page of one of them is
/// (<see cref="ReadGraphQlOperationUseCase"/>): with <see cref="ApiNotInCatalogueException"/> for an API the caller does not see, that has
/// no contract in force yet or that is no GraphQL one, and with <see cref="ApiWithoutOwnerException"/> for one no team owns.
/// </summary>
public sealed class ListGraphQlOperationsUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IKeptGraphQlGateway schemas, IUserAuthorization authorization)
{
    public async Task<GraphQlOperationsViewModel> HandleAsync(ListGraphQlOperationsQuery query, CancellationToken cancellationToken)
    {
        var last = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        var api = last.GraphQlApi(query.Api);
        var served = (await operations.ReadAsync(api, cancellationToken))?.Operations ?? [];
        var kept = await schemas.GraphQlOfAsync(api, cancellationToken);
        var schema = (kept ?? CatalogueGraphQl.Unreadable).ToSchema();
        var described = schema.Operations().ToLookup(operation => operation.Key());
        return new GraphQlOperationsViewModel(
            api,
            GraphQlReadings.Of(kept, served),
            [.. served.Select(operation => GraphQlOperationLineViewModel.Of(operation.Key, described[operation.Key].FirstOrDefault()))],
            [.. schema.Subscriptions()]);
    }
}
