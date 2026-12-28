using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: a creation asked with an idempotency key ended with this answer; none when Foundry refused it.</summary>
public sealed record EndRepeatableCallCommand(RepeatableCallId Id, CallPrint Print, CallAnswer? Answer);
