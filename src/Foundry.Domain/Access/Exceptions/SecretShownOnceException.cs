namespace Foundry.Domain.Access;

/// <summary>Refusal: the first call with this idempotency key made what was asked, and its answer held a secret Foundry shows once.</summary>
public sealed class SecretShownOnceException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SecretShownOnce";
}
