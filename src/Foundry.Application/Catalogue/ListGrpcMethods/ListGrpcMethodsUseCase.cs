using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ListGrpcMethodsQuery"/> (FR-101): the methods of a gRPC service as the last pass kept them, never read in Microcks, each
/// with what its contract says of it. Refused as the page of one of them is (<see cref="ReadGrpcMethodUseCase"/>): with
/// <see cref="ApiNotInCatalogueException"/> for an API the caller does not see, that has no contract in force yet or that is no gRPC service, and
/// with <see cref="ApiWithoutOwnerException"/> for one no team owns.
/// </summary>
public sealed class ListGrpcMethodsUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IKeptGrpcGateway contracts, IUserAuthorization authorization)
{
    public async Task<GrpcMethodsViewModel> HandleAsync(ListGrpcMethodsQuery query, CancellationToken cancellationToken)
    {
        var last = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        var api = last.GrpcService(query.Api);
        var served = (await operations.ReadAsync(api, cancellationToken))?.Operations ?? [];
        var kept = await contracts.GrpcOfAsync(api, cancellationToken);
        var described = (kept?.Methods ?? []).ToLookup(method => method.Name);
        return new GrpcMethodsViewModel(
            api,
            GrpcReadings.Of(kept),
            kept?.Description,
            kept?.Deprecated is true,
            [.. served.Select(operation => GrpcMethodLineViewModel.Of(operation.Key, described[operation.Key].FirstOrDefault()))])
        {
            Imports = kept?.Imports ?? [],
        };
    }
}
