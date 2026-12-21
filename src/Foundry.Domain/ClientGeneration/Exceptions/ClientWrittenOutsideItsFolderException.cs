namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: while it wrote the client, the generator created, changed or removed a file of the repository outside the folder
/// of that client (FR-408, FR-401, EP-004-S09 Q4): a contract chooses neither the names nor the place of the code generated.
/// </summary>
public sealed class ClientWrittenOutsideItsFolderException(string folder, IReadOnlyList<string> files) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientWrittenOutsideItsFolder";

    /// <summary>The folder of the client, relative to the root of the repository: <c>src/Generated/HostileApi</c>.</summary>
    public string Folder { get; } = folder;

    /// <summary>The files touched outside it, relative to the root of the repository, in ordinal order.</summary>
    public IReadOnlyList<string> Files { get; } = files;
}
