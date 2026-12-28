namespace Foundry.Domain.Access;

/// <summary>Refusal: a first call with this idempotency key has no answer yet: it still runs, or stopped before its end.</summary>
public sealed class FirstCallRunningException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "FirstCallRunning";
}
