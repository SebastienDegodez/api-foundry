namespace Foundry.Domain.Access;

/// <summary>A call of an agent, and when it was made (A6.11).</summary>
public sealed record AgentHistoryEntry(AgentCall Call, DateTimeOffset At);
