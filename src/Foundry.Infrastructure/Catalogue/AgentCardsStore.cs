using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The card of the agent of each API, one document per API (<see cref="KeptAgentCardDocument"/>), where the instance keeps its state. The cards
/// published stay in memory for <see cref="KeptAtMost"/>: the search asks for them at each letter typed, and a pass changes them every few minutes.
/// </summary>
internal sealed class AgentCardsStore(IApiDocuments documents, Action<string>? skipped = null, TimeProvider? clock = null) : IAgentCardsStoreGateway
{
    /// <summary>The folder of the documents, and their table.</summary>
    internal const string Folder = "agent-cards", Table = "agent_cards";

    /// <summary>How long the cards published stay in memory at most before they are read again, as the catalogue does.</summary>
    internal static readonly TimeSpan KeptAtMost = FileCatalogueStore.KeptAtMost;

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;
    private readonly TimeProvider clock = clock ?? TimeProvider.System;
    private volatile PublishedCards? kept;

    public Task WriteAsync(ApiName api, FolderAgentCard card, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(card);
        return documents.WriteAsync(api, KeptAgentCardDocument.TextOf(card), cancellationToken);
    }

    public async Task<KeptAgentCard> OfAsync(ApiName api, CancellationToken cancellationToken) => (await InFolderAsync(api, cancellationToken)).Card;

    public async Task<FolderAgentCard> InFolderAsync(ApiName api, CancellationToken cancellationToken) =>
        await documents.OfAsync(api, cancellationToken) is { } document ? KeptAgentCardDocument.Read(document, skipped) ?? FolderAgentCard.None : FolderAgentCard.None;

    public async Task<IReadOnlyDictionary<ApiName, PublishedAgentCard>> PublishedAmongAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        if (kept is { } known && clock.GetElapsedTime(known.ReadAt) < KeptAtMost && known.Asked.SetEquals(apis))
        {
            return known.Cards;
        }

        var readAt = clock.GetTimestamp();
        var cards = await ReadAmongAsync(apis, cancellationToken);
        kept = new PublishedCards([.. apis], cards, readAt);
        return cards;
    }

    private async Task<Dictionary<ApiName, PublishedAgentCard>> ReadAmongAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        (await documents.AmongAsync(apis, reason => skipped("Ignored the agent card of an API: " + reason), cancellationToken))
            .Select(document => (Api: document.Key, KeptAgentCardDocument.Read(document.Value, skipped)?.Card.Published))
            .Where(card => card.Published is not null)
            .ToDictionary(card => card.Api, card => card.Published!);

    /// <summary>The cards published among the APIs asked, and when they were read (a timestamp of the clock).</summary>
    private sealed record PublishedCards(HashSet<ApiName> Asked, IReadOnlyDictionary<ApiName, PublishedAgentCard> Cards, long ReadAt);
}
