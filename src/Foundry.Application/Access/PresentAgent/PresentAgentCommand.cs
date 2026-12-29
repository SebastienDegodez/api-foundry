using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: an agent presents itself with a token its issuer gave it (A6.5).</summary>
public sealed record PresentAgentCommand(RoleDecisionId Id, PersonAgent Agent);
