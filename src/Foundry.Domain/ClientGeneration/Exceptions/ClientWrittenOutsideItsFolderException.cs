namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: while the generator wrote the client, a file of the repository outside the folder of that client was created,
/// changed or removed, by the generator or by another program (FR-408, FR-401, EP-004-S09 Q4): a contract chooses neither the
/// names nor the place of the code generated.
/// </summary>
public sealed class ClientWrittenOutsideItsFolderException(RepositoryPath folder, IReadOnlyList<RepositoryPath> files) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientWrittenOutsideItsFolder";

    /// <summary>The folder of the client: <c>src/Generated/HostileApi</c>.</summary>
    public RepositoryPath Folder { get; } = folder;

    /// <summary>The files touched outside it, in ordinal order.</summary>
    public IReadOnlyList<RepositoryPath> Files { get; } = files;
}
