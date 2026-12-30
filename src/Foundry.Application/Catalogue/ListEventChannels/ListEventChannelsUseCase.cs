using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ListEventChannelsQuery"/> (FR-201): the channel of each operation of an Events API as the last pass kept it, without its
/// mock, for the context of the API an agent reads; none for an API of another protocol. Refused as the page of one channel is
/// (<see cref="ReadEventChannelUseCase"/>): with <see cref="ApiNotInCatalogueException"/> for an API the caller does not see, and with
/// <see cref="ApiWithoutOwnerException"/> for one no team owns.
/// </summary>
public sealed class ListEventChannelsUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IKeptEventChannelsGateway channels, IUserAuthorization authorization)
{
    public async Task<IReadOnlyList<EventChannelViewModel>> HandleAsync(ListEventChannelsQuery query, CancellationToken cancellationToken)
    {
        var last = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        var entry = last?.Entries.Named(query.Api) ?? throw new ApiNotInCatalogueException(query.Api);
        last.RequireOwned(query.Api);
        if (!entry.Api.ServesEvents())
        {
            return [];
        }

        var api = entry.Api.Identity;
        var served = await operations.ReadAsync(api, cancellationToken);
        var kept = await channels.ChannelsOfAsync(api, cancellationToken);
        return [.. (served?.Operations ?? []).Select(operation => EventChannelViewModel.Of(api, operation.Name, kept))];
    }
}
