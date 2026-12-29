using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: a person lets a connected agent of theirs propose, or no longer (A6.10).</summary>
public sealed record ChangeAgentRightsCommand(RoleDecisionId Id, AgentReference Agent, bool MayPropose);
