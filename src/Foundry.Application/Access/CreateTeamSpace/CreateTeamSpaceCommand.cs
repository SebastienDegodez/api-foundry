using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: an administrator of the instance creates a team space, its identifier for ever and the name it is shown under (A2.2).</summary>
public sealed record CreateTeamSpaceCommand(RoleDecisionId Id, TypedSpace Space, string Person);
