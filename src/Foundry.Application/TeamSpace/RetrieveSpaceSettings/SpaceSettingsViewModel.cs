namespace Foundry.Application.TeamSpace;

/// <summary>
/// Read model: the pull request language of a team space (§11 Languages) and how many days it keeps the traffic it receives
/// (§11 Données, H3), with the bounds of the retention. A value <c>config.yaml</c> holds but that is not one is given as
/// written, marked not valid, so that it can be fixed. <paramref name="Manageable"/>: whether who reads them may
/// change them.
/// </summary>
public sealed record SpaceSettingsViewModel(
    string Language,
    bool LanguageValid,
    string RetentionDays,
    bool RetentionValid,
    long RetentionMinimum,
    long RetentionMaximum,
    bool Manageable);
