using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: a person disconnects an agent, theirs or, for an administrator of the instance, anyone's (A6.10).</summary>
public sealed record DisconnectAgentCommand(RoleDecisionId Id, AgentReference Agent);
