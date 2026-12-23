namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: no .NET SDK is in the PATH of the person's machine, and it compiles the consumer's code (FR-505).</summary>
public sealed class DotnetMissingException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "DotnetMissing";
}
