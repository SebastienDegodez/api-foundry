namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: no C# project of the repository compiles the client (FR-505): no compiler says what a migration touches.</summary>
public sealed class ConsumerProjectMissingException(string folder) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ConsumerProjectMissing";

    /// <summary>The folder of the client, relative to the root of the repository.</summary>
    public string Folder { get; } = folder;
}
