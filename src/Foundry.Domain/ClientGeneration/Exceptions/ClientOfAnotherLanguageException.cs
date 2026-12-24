namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the folder of the client holds a client Kiota wrote in another language (FR-405, FR-410), which the generation would
/// replace: by hand, or because the file system tells <c>src/Generated/Orders</c> and <c>src/generated/orders</c> as one.
/// </summary>
public sealed class ClientOfAnotherLanguageException(string folder, LockedLanguage found) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientOfAnotherLanguage";

    /// <summary>The folder, relative to the root of the repository: <c>src/generated/acme_payments</c>.</summary>
    public string Folder { get; } = folder;

    /// <summary>The language of the client found there.</summary>
    public LockedLanguage Found { get; } = found;
}
