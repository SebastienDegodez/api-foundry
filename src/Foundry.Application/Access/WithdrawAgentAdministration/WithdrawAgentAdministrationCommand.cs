using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: a person takes back what a connected agent of theirs administers (A6.8).</summary>
public sealed record WithdrawAgentAdministrationCommand(RoleDecisionId Id, AgentReference Agent);
