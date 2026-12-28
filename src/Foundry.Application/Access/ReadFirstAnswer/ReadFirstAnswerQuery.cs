using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Query: the answer the first call with this idempotency key received, for a call that asks this.</summary>
public sealed record ReadFirstAnswerQuery(RepeatableCallId Id, CallPrint Print);
