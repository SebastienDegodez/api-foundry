namespace Foundry.Domain.Access;

/// <summary>What was recorded of an agent, who did it (the agent itself, by the name of its client, when it asks) and when.</summary>
public sealed record AgentMoment(AgentAnswer Answer, RoleTrace Trace);
