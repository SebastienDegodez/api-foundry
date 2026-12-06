namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a generation whose team configuration has no seed (E1.7): names the file and the missing key; the entry
/// point picks the message.
/// </summary>
public sealed class SeedMissingException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "SeedMissing";

    private const string ConfigurationFile = ".foundry/config.yaml";
    private const string MissingKey = "seed";

    /// <summary>The configuration file that lacks the key.</summary>
    public string File { get; } = ConfigurationFile;

    /// <summary>The missing key.</summary>
    public string Key { get; } = MissingKey;
}
