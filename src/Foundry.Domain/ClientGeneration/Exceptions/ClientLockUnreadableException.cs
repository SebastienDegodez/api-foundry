namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the file beside the client is not a lock Kiota wrote, or no longer is, as one a merge left in conflict (FR-405,
/// EP-004-S04 Q4): neither its version nor its operations can be read, so <c>--update</c> does not go on from it either.
/// </summary>
public sealed class ClientLockUnreadableException(string lockFile) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientLockUnreadable";

    /// <summary>The lock, relative to the root of the repository: <c>src/Generated/AcmePayments/kiota-lock.json</c>.</summary>
    public string Lock { get; } = lockFile;
}
