namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Kiota ended the generation of a typed client with an exit code other than 0 (EP-004-S02): what it wrote on its outputs
/// is told as it is; Foundry neither retries nor retouches what it may have written.
/// </summary>
public sealed class ClientGenerationFailedException(int exitCode, string output) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientGenerationFailed";

    public int ExitCode { get; } = exitCode;

    /// <summary>What Kiota wrote, its standard output then its error output.</summary>
    public string Output { get; } = output;
}
