using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadEventChannelQuery"/> (FR-101, FR-103): the channel of an operation of an Events API, its messages and the servers
/// it is on, the examples Microcks holds of them, where it sends them when it does, and the address of the operation in the Microcks at
/// <c>mocks</c>, none when Foundry knows none, as the last pass kept them, never read in Microcks. What Foundry could not read is said (<see cref="ChannelReading"/>), never
/// made up. Refused as the page of an operation of a REST API is: with <see cref="ApiNotInCatalogueException"/> for an API the caller does
/// not see or that has no contract in force yet, with <see cref="ApiWithoutOwnerException"/> for one no team owns, and with
/// <see cref="OperationNotFoundException"/> for an operation the version in force does not serve as an event.
/// </summary>
public sealed class ReadEventChannelUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IKeptEventChannelsGateway channels, Uri? mocks, IUserAuthorization authorization)
{
    public async Task<EventChannelViewModel> HandleAsync(ReadEventChannelQuery query, CancellationToken cancellationToken)
    {
        var last = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        if (last?.Entries.Named(query.Api) is not { Proposal: null } entry)
        {
            throw new ApiNotInCatalogueException(query.Api);
        }

        last.RequireOwned(query.Api);
        var api = entry.Api.Identity;
        List<string> known = [.. (await operations.ReadAsync(api, cancellationToken))?.Operations.Select(operation => operation.Name) ?? []];
        if (!entry.Api.ServesEvents() || !known.Contains(query.Operation))
        {
            throw new OperationNotFoundException(query.Api, query.Operation) { Known = known };
        }

        var kept = await channels.ChannelsOfAsync(api, cancellationToken);
        var console = mocks is null ? null : MicrocksPage.Of(mocks, api, new OperationKey(query.Operation));
        return EventChannelViewModel.Of(api, query.Operation, kept) with
        {
            Mock = EventMockViewModel.Of(entry, query.Operation, kept, console),
            MicrocksUrl = console?.Value,
        };
    }
}
