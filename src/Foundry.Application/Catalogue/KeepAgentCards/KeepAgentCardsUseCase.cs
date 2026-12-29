using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="KeepAgentCardsCommand"/>, after <see cref="ProjectCatalogueUseCase"/> in the same pass: for each API of the catalogue with
/// a contract, the card beside it is read when it changed, and published when it has no fault; a refused one leaves the last valid card published.
/// An API whose folder holds no card, or whose repository is no longer bound to a team, has none any more; nor has one that is only proposed. One whose repository does not
/// answer keeps its last card; the others are read, and the pass tells it at its end. The other APIs of the folder are kept with the card.
/// </summary>
public sealed class KeepAgentCardsUseCase(ICatalogueStoreGateway catalogue, IAgentCardFilesGateway files, IAgentCardReaderGateway reader, IAgentCardsStoreGateway cards)
{
    public async Task HandleAsync(KeepAgentCardsCommand command, CancellationToken cancellationToken)
    {
        if (await catalogue.ReadAsync(cancellationToken) is not { } last)
        {
            return;
        }

        var places = await files.PlacesAsync(cancellationToken);
        var folders = places.SelectMany(api => api, (api, place) => (Api: api.Key, place.Folder)).ToLookup(one => one.Api, one => one.Folder);
        var neighbours = new FolderNeighbours(folders, last.Entries);
        var failures = new List<Exception>();
        foreach (var entry in last.Entries)
        {
            var api = entry.Api.Identity;
            if (await KeepAsync(api, entry.Proposal is null ? places[api].FirstOrDefault() : null, neighbours, cancellationToken) is { } unavailable)
            {
                failures.Add(new AgentCardNotReadException(api.Name, unavailable));
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }

    /// <summary>Keeps the card of this API, and gives what stopped its reading; none when the repository answered.</summary>
    private async Task<CatalogueRepositoryUnavailableException?> KeepAsync(ApiIdentity api, AgentCardPlace? place, FolderNeighbours neighbours, CancellationToken cancellationToken)
    {
        var kept = await cards.InFolderAsync(api.Name, cancellationToken);
        var folder = kept with { SharedWith = neighbours.Of(api, kept.SharedWith) };
        var (card, stopped) = place is null ? (KeptAgentCard.None, null) : await NextAsync(place, folder, cancellationToken);
        var next = folder with { Card = card };
        if (next != kept)
        {
            // The card of an API is its one write: each API stands alone.
            await cards.WriteAsync(api.Name, next, cancellationToken);
        }

        return stopped;
    }

    private async Task<(KeptAgentCard Card, CatalogueRepositoryUnavailableException? Stopped)> NextAsync(AgentCardPlace place, FolderAgentCard kept, CancellationToken cancellationToken)
    {
        try
        {
            return (await ListedAsync(place, kept, cancellationToken), null);
        }
        catch (CatalogueRepositoryUnavailableException unavailable)
        {
            return (kept.Card, unavailable);
        }
    }

    private async Task<KeptAgentCard> ListedAsync(AgentCardPlace place, FolderAgentCard kept, CancellationToken cancellationToken)
    {
        if (kept.NameBeside(place.Contract).In(await files.FilesInAsync(place.Folder, cancellationToken)) is not { } file)
        {
            return KeptAgentCard.None;
        }

        return kept.Card.Known(file) ?? await ReadAsync(place.Folder, file, kept.Card, cancellationToken);
    }

    /// <summary>What the file, just read, makes of the card kept; withdrawn since it was listed, the next pass sees it.</summary>
    private async Task<KeptAgentCard> ReadAsync(RepositoryFolder folder, RepositoryFile file, KeptAgentCard kept, CancellationToken cancellationToken) =>
        await files.TextOfAsync(folder, file, cancellationToken) is { } text ? kept.Following(file, text, reader.Read(text.Written)) : kept;
}
