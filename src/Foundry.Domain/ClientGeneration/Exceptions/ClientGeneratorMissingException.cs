namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client generator is not installed at the version Foundry pins (FR-401, EP-004-S02 AC-04): none found in the PATH,
/// or another version. Nothing is written.
/// </summary>
public sealed class ClientGeneratorMissingException(GeneratorVersion expected, GeneratorVersion? installed) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientGeneratorMissing";

    /// <summary>The version Foundry pins.</summary>
    public GeneratorVersion Expected { get; } = expected;

    /// <summary>The version found; none when no generator was found.</summary>
    public GeneratorVersion? Installed { get; } = installed;
}
