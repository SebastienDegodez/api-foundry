using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: an administrator of the instance archives a team space that owns no API any more (A2.2).</summary>
public sealed record ArchiveTeamSpaceCommand(RoleDecisionId Id, string? Space, string Person);
