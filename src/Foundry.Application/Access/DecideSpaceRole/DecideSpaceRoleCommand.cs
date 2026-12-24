using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Command: an administrator of the instance gives a group a role in a team space, or withdraws it when
/// the choice names none (A2.2).
/// </summary>
public sealed record DecideSpaceRoleCommand(RoleDecisionId Id, TeamSpaceId Space, GroupRoleChoice Choice, string Person);
