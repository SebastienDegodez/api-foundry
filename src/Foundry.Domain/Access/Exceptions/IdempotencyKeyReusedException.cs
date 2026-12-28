namespace Foundry.Domain.Access;

/// <summary>Refusal: this idempotency key already served for a call that asked something else.</summary>
public sealed class IdempotencyKeyReusedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "IdempotencyKeyReused";
}
