using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The card of the agent of each API, one document per API (<see cref="KeptAgentCardDocument"/>), where the instance keeps its state.</summary>
internal sealed class AgentCardsStore(IApiDocuments documents, Action<string>? skipped = null) : IAgentCardsStoreGateway
{
    /// <summary>The folder of the documents, and their table.</summary>
    internal const string Folder = "agent-cards", Table = "agent_cards";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public Task WriteAsync(ApiName api, KeptAgentCard card, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(card);
        return documents.WriteAsync(api, KeptAgentCardDocument.TextOf(api, card), cancellationToken);
    }

    public async Task<KeptAgentCard> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        await documents.OfAsync(api, cancellationToken) is { } document ? KeptAgentCardDocument.Read(document, skipped)?.Kept() ?? KeptAgentCard.None : KeptAgentCard.None;

    public async Task<IReadOnlyDictionary<ApiName, PublishedAgentCard>> PublishedAmongAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        (await documents.AmongAsync(apis, reason => skipped("Ignored the agent card of an API: " + reason), cancellationToken))
            .Select(document => KeptAgentCardDocument.Read(document, skipped))
            .Where(document => document?.Published is not null)
            .ToDictionary(document => new ApiName(document!.Api), document => document!.Published!.Card());
}
