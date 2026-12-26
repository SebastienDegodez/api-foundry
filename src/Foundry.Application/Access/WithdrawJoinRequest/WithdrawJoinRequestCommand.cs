using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: a person takes back a request of theirs (A2.10).</summary>
public sealed record WithdrawJoinRequestCommand(JoinRequestId Request);
