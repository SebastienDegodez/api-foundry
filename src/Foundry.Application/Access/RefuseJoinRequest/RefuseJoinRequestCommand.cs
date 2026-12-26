using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: an administrator of the space or of the instance refuses a request (A2.11).</summary>
public sealed record RefuseJoinRequestCommand(JoinRequestId Request, string Person);
