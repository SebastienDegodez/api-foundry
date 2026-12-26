using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: an administrator of the instance restores an archived team space (A2.2).</summary>
public sealed record RestoreTeamSpaceCommand(RoleDecisionId Id, string? Space, string Person);
