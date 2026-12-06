namespace Foundry.Application.TeamSpace;

/// <summary>
/// Read model: the team space, its seed when it has one (null otherwise), the language of its pull requests and its
/// examples mode (E1.7, E1.16, E1.20).
/// </summary>
public sealed record TeamSettingsViewModel(string TeamSpace, string? Seed, string PrLanguage, string Examples);
