namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// The settings of the Settings screen as Foundry reads <c>config.yaml</c> at run time (PRD §19, §10, §11 Languages and
/// Données): whether the text is one YAML document, its <c>prLanguage</c> as a scalar, and its
/// <c>traffic.retentionDays</c> as written (a scalar, quoted or not) and as a whole number of days, only when it is one,
/// before any bound: the reception keeps only 1 to 30 days, and reads any other value as 7.
/// </summary>
public sealed record ConfiguredSettings(bool SingleDocument, string? Language, string? RetentionWritten, long? RetentionDays)
{
    /// <summary>What a team folder that cannot read a configuration gives: nothing.</summary>
    public static ConfiguredSettings Unread() => new(false, null, null, null);
}
