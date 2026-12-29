using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Query: what an agent did (A6.11), these rows of it.</summary>
public sealed record ReadAgentHistoryQuery(AgentReference Agent, AgentHistoryRows Rows);
