namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// What a team wrote in its <c>.foundry/rules/audit.yaml</c>, as read and not yet checked: its version, the sets it turns
/// on, and the level of its rules (rule identifier to <c>error</c>, <c>warning</c> or <c>disabled</c>).
/// </summary>
public sealed record AuditRuleChoices(int Version, IReadOnlyList<string> Sets, IReadOnlyDictionary<string, string> Levels);
