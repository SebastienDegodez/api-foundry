using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue: where the card of the agent that serves an API stands, as the last pass found it beside the
/// contract, so that another context counts it without reading it. Implemented by <c>AgentCardStates</c> of the catalogue.
/// </summary>
public interface IAgentCardStates
{
    /// <summary>The state of the card of this API; <see cref="AgentCardState.None"/> for an API that has none.</summary>
    Task<AgentCardState> OfAsync(ApiName api, CancellationToken cancellationToken);
}

/// <summary>No card, the last one published, or something to correct in it, whatever was published before.</summary>
public enum AgentCardState
{
    None,
    Published,
    ToCorrect,
}
