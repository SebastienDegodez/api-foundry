using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="KeepAgentCardsCommand"/>, after <see cref="ProjectCatalogueUseCase"/> in the same pass: for each API of the catalogue with
/// a contract, the card beside it is read when it changed, and published when it has no fault; a refused one leaves the last valid card published.
/// An API whose folder holds no card, or whose repository is no longer bound to a team, has none any more; nor has one that is only proposed. One whose repository does not
/// answer keeps its last card; the others are read, and the pass tells it at its end.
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
        var failures = new List<Exception>();
        foreach (var entry in last.Entries)
        {
            try
            {
                await KeepAsync(entry.Api.Identity.Name, entry.Proposal is null ? places.GetValueOrDefault(entry.Api.Identity) : null, cancellationToken);
            }
            catch (CatalogueRepositoryUnavailableException unavailable)
            {
                failures.Add(new AgentCardNotReadException(entry.Api.Identity.Name, unavailable));
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }

    private async Task KeepAsync(ApiName api, AgentCardPlace? place, CancellationToken cancellationToken)
    {
        var kept = await cards.OfAsync(api, cancellationToken);
        var next = place is null ? KeptAgentCard.None : await NextAsync(place, kept, cancellationToken);
        if (next != kept)
        {
            // The card of an API is its one write: each API stands alone.
            await cards.WriteAsync(api, next, cancellationToken);
        }
    }

    private async Task<KeptAgentCard> NextAsync(AgentCardPlace place, KeptAgentCard kept, CancellationToken cancellationToken)
    {
        if (place.Name.In(await files.FilesInAsync(place.Folder, cancellationToken)) is not { } file)
        {
            return KeptAgentCard.None;
        }

        return kept.Known(file) ?? await ReadAsync(place.Folder, file, kept, cancellationToken);
    }

    /// <summary>What the file, just read, makes of the card kept; withdrawn since it was listed, the next pass sees it.</summary>
    private async Task<KeptAgentCard> ReadAsync(RepositoryFolder folder, RepositoryFile file, KeptAgentCard kept, CancellationToken cancellationToken) =>
        await files.TextOfAsync(folder, file, cancellationToken) is { } text ? kept.Following(file, text, reader.Read(text.Written)) : kept;
}
