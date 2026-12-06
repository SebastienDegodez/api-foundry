namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a setting of <c>config.yaml</c> that cannot be changed line by line (§10, E5.3): its block is written inline
/// (<c>traffic: {…}</c>). Names the setting; the team changes it in its folder.
/// </summary>
public sealed class SettingNotEditableException(string setting) : InvalidOperationException(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "SettingNotEditable";

    /// <summary>The setting, its block and key (<c>traffic.retentionDays</c>).</summary>
    public string Setting { get; } = setting;
}
