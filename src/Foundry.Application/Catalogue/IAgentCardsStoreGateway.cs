using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: where the pass of the catalogue keeps the card of the agent of each API.</summary>
public interface IAgentCardsStoreGateway : IKeptAgentCardsGateway
{
    /// <summary>Keeps this card in place of the one kept before for the API.</summary>
    Task WriteAsync(ApiName api, KeptAgentCard card, CancellationToken cancellationToken);
}
