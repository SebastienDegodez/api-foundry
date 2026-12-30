using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadGraphQlOperationQuery"/> (FR-101, FR-103, FR-105): a query or a modification of a GraphQL API, what it takes, what
/// it gives and its call, sent to the mock in the Microcks at <c>mocks</c>, none when Foundry knows none, as the last pass kept its schema,
/// never read in Microcks. What Foundry could not read is said (<see cref="GraphQlReading"/>), never made up. Refused as the page of an
/// operation of a REST API is: with <see cref="ApiNotInCatalogueException"/> for an API the caller does not see, that has no contract in
/// force yet or that is no GraphQL one, with <see cref="ApiWithoutOwnerException"/> for one no team owns, and with
/// <see cref="OperationNotFoundException"/> for an operation the version in force does not serve.
/// </summary>
public sealed class ReadGraphQlOperationUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IKeptGraphQlGateway schemas, Uri? mocks, IUserAuthorization authorization)
{
    public async Task<GraphQlOperationViewModel> HandleAsync(ReadGraphQlOperationQuery query, CancellationToken cancellationToken)
    {
        var last = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        var api = last.GraphQlApi(query.Api);
        List<string> known = [.. (await operations.ReadAsync(api, cancellationToken))?.Operations.Select(operation => operation.Key) ?? []];
        if (!known.Contains(query.Operation))
        {
            throw new OperationNotFoundException(query.Api, query.Operation) { Known = known };
        }

        var page = GraphQlOperationViewModel.Of(
            api, query.Operation, await schemas.GraphQlOfAsync(api, cancellationToken), mocks is null ? null : MockAddress.OfGraphQl(mocks, api));
        return page with { MicrocksUrl = mocks is null ? null : MicrocksPage.Of(mocks, api, new OperationKey(GraphQlOperation.NameIn(query.Operation))).Value };
    }
}
