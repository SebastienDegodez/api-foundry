namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The client generator is not there at the version expected (FR-401, EP-004-S02 AC-04): none, on the server or for an SDK repository,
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
