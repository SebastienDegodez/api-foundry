using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the card of the agent of each API the last pass of the catalogue kept, as the portal reads it; the portal never reads a repository.</summary>
public interface IKeptAgentCardsGateway
{
    /// <summary>The card kept of this API; none before a pass kept one.</summary>
    Task<KeptAgentCard> OfAsync(ApiName api, CancellationToken cancellationToken);
}
