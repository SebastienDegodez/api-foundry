namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a threshold edit when the team space has no <c>.foundry/config.yaml</c> of its own to revise (E5.3, §11
/// Isolation): none, one that is not UTF-8 text, or one whose real path leaves the team space. A revision of an empty text
/// would replace the whole file.
/// </summary>
public sealed class ConfigurationNotFoundException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ConfigurationNotFound";
}
