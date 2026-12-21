namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the lock Kiota wrote beside the client does not name a contract Foundry served, so the version to reproduce is
/// unknown (FR-405, EP-004-S04 Q4): only <c>--update</c>, which takes the contract in force, goes on from it.
/// </summary>
public sealed class ClientLockNotFromFoundryException(string lockFile) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientLockNotFromFoundry";

    /// <summary>The lock, relative to the root of the repository: <c>src/Generated/AcmePayments/kiota-lock.json</c>.</summary>
    public string Lock { get; } = lockFile;
}
