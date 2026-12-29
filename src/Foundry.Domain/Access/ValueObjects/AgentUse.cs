namespace Foundry.Domain.Access;

/// <summary>A call of an agent that Foundry served, and when (A6.10).</summary>
public sealed record AgentUse(PersonAgent Agent, DateTimeOffset At);
