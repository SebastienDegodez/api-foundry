namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: this folder is no SDK repository Foundry initialised: this file is missing or cannot be read (EP-007). Nothing is written.</summary>
public sealed class SdkManifestUnreadableException(string file) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkManifestUnreadable";

    public string File { get; } = file;
}
