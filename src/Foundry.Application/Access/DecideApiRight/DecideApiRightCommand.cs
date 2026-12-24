using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Command: an administrator of the space or of the instance gives a group or a person a right on a single API of a team space, or withdraws it
/// when the choice names none (A2.2).
/// </summary>
public sealed record DecideApiRightCommand(RoleDecisionId Id, TeamSpaceId Space, ApiRightChoice Choice, string Person);
