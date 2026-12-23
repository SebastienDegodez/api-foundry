namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: the repository holds no lock of a client of this API (FR-505), so no version to migrate from.</summary>
public sealed class ClientNotGeneratedException(string lockFile) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientNotGenerated";

    /// <summary>The lock looked for, relative to the root of the repository.</summary>
    public string Lock { get; } = lockFile;
}
