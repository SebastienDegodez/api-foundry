using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: a person refuses an agent of theirs that waits (A6.5).</summary>
public sealed record RefuseAgentCommand(RoleDecisionId Id, AgentClient Client);
