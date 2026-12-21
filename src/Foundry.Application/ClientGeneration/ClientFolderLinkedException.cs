namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the folder of the client, or a folder that holds it (<c>src</c>, <c>src/Generated</c>), is a link (FR-408,
/// EP-004-S09 Q4): Kiota would write, and with its option that cleans the folder remove, where the link leads, perhaps out
/// of the repository, so it does not run and nothing is written.
/// </summary>
public sealed class ClientFolderLinkedException(string link) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientFolderLinked";

    /// <summary>The link, relative to the root of the repository: <c>src/Generated</c>.</summary>
    public string Link { get; } = link;
}
