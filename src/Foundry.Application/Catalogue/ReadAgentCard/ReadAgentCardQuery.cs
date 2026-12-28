using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the card of the agent that serves an API, published by its owner team (PRD of the portal, §12).</summary>
public sealed record ReadAgentCardQuery(ApiName Api);
