using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Command: a person asks to join a team space (A2.10).</summary>
public sealed record AskToJoinCommand(JoinRequestId Id, TeamSpaceId Space);
