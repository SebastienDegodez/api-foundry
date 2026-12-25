using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Command: an administrator of the space or of the instance accepts a request, by a decision on a role under its own identifier (A2.11); the role is
/// the one proposed when they choose none.
/// </summary>
public sealed record AcceptJoinRequestCommand(RoleDecisionId Id, JoinRequestId Request, SpaceRole? Role, string Person);
