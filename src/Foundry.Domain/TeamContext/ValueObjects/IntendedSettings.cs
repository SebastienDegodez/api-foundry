namespace Foundry.Domain.TeamContext;

/// <summary>
/// The settings a revision of <c>config.yaml</c> intends (E5.3, PRD §19, §10): its pull request language and its retention as
/// written, each the one the team space keeps when the edit leaves it out. The revised configuration must read back with
/// exactly these settings, as one YAML document, or the revision is refused.
/// </summary>
public sealed record IntendedSettings(string? Language, string? RetentionWritten)
{
    /// <summary>Whether a configuration read back with these settings holds the intended ones.</summary>
    public bool ReadBackAs(bool singleDocument, string? language, string? retentionWritten) =>
        singleDocument && language == Language && retentionWritten == RetentionWritten;
}
