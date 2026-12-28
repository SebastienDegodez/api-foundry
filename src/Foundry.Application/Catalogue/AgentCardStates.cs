using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The implementation of <see cref="IAgentCardStates"/>, on the cards the last pass kept. No entry point: the downstream adapters call it through the interface.</summary>
public sealed class AgentCardStates(IKeptAgentCardsGateway cards) : IAgentCardStates
{
    public async Task<AgentCardState> OfAsync(ApiName api, CancellationToken cancellationToken) => await cards.OfAsync(api, cancellationToken) switch
    {
        { Refused: not null } => AgentCardState.ToCorrect,
        { Published: not null } => AgentCardState.Published,
        _ => AgentCardState.None,
    };
}
