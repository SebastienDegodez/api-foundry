using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: where the pass of the catalogue keeps the card of the agent of each API.</summary>
public interface IAgentCardsStoreGateway : IKeptAgentCardsGateway
{
    /// <summary>The card kept of this API, with the APIs of its folder; none before a pass kept one.</summary>
    Task<FolderAgentCard> InFolderAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>Keeps this card, with the APIs of its folder, in place of the one kept before for the API.</summary>
    Task WriteAsync(ApiName api, FolderAgentCard card, CancellationToken cancellationToken);
}
