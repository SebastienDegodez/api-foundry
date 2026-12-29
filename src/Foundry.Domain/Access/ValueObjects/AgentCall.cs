namespace Foundry.Domain.Access;

/// <summary>A call of an agent to Foundry (A6.11): what it asked, and what became of it.</summary>
public sealed record AgentCall(AgentAction Action, AgentResult Result);
