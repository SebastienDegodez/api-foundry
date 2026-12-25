using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: an administrator of the instance changes the name a team space is shown under; its identifier stays (A2.2).</summary>
public sealed record RenameTeamSpaceCommand(RoleDecisionId Id, TypedSpace Space, string Person);
