using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: a creation asked with an idempotency key starts.</summary>
public sealed record StartRepeatableCallCommand(RepeatableCallId Id, CallPrint Print);
