using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the card of the agent that serves an API, as its team wrote it, for another agent to connect to it.</summary>
public sealed record ReadRawAgentCardQuery(ApiName Api);
