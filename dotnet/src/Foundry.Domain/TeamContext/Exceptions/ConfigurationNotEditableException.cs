namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a revision of <c>.foundry/config.yaml</c> that Foundry would not read back as intended (PRD §19, §10, E5.3):
/// not one YAML document, or its pull request language or its retention read otherwise than written. Nothing is prepared;
/// the team changes the file in its folder.
/// </summary>
public sealed class ConfigurationNotEditableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ConfigurationNotEditable";
}
