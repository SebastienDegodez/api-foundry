namespace Foundry.Domain.Access;

/// <summary>What was recorded of an agent, and when.</summary>
public sealed record AgentMoment(AgentAnswer Answer, DateTimeOffset At);
