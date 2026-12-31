using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadGrpcMethodQuery"/> (FR-101, FR-103, FR-105): a method of a gRPC service, the messages it takes and gives, what the
/// mock does of its streams, its call, and the examples its mock answers with (FR-104), as the last pass kept them, never read in Microcks, called
/// at the address the administrator gave. What Foundry could not read is said
/// (<see cref="GrpcReading"/>), never made up. Refused as the page of an operation of a REST API is: with
/// <see cref="ApiNotInCatalogueException"/> for an API the caller does not see, that has no contract in force yet or that is no gRPC service,
/// with <see cref="ApiWithoutOwnerException"/> for one no team owns, and with <see cref="OperationNotFoundException"/> for a method the version
/// in force does not serve.
/// </summary>
public sealed class ReadGrpcMethodUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IKeptGrpcGateway contracts, MicrocksAddresses microcks, IUserAuthorization authorization)
{
    public async Task<GrpcMethodViewModel> HandleAsync(ReadGrpcMethodQuery query, CancellationToken cancellationToken)
    {
        var last = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        var api = last.GrpcService(query.Api);
        List<string> known = [.. (await operations.ReadAsync(api, cancellationToken))?.Operations.Select(operation => operation.Key) ?? []];
        if (!known.Contains(query.Method))
        {
            throw new OperationNotFoundException(query.Api, query.Method) { Known = known };
        }

        var kept = await contracts.GrpcOfAsync(api, cancellationToken);
        return GrpcMethodViewModel.Of(api, query.Method, kept, microcks.Grpc).With(GrpcMockViewModel.Of(last!.Entries.Named(query.Api)!, query.Method, kept, microcks)) with
        {
            MockAddress = GrpcMockAddressViewModel.Of(microcks.Grpc),
            MicrocksUrl = microcks.Console is { } console ? MicrocksPage.Of(console, api, new OperationKey(query.Method)).Value : null,
        };
    }
}
