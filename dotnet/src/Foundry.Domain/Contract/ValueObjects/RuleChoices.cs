namespace Foundry.Domain.Contract;

/// <summary>
/// What a team chose in its <c>.foundry/rules/audit.yaml</c> (E1.18), checked: the groups it turns on and the level of
/// its rules. An entry Foundry does not know is refused, naming it.
/// </summary>
public sealed record RuleChoices(RuleGroups Groups, RuleSettings Settings)
{
    /// <summary>The choices of these sets and levels (rule identifier to <c>error</c>, <c>warning</c> or <c>disabled</c>).</summary>
    public static RuleChoices Of(IEnumerable<string> sets, IReadOnlyDictionary<string, string> levels)
    {
        var groups = new RuleGroups([RuleGroup.Foundry, .. sets.Select(Group)]);
        return new RuleChoices(groups, new RuleSettings(levels.Select(level => KeyValuePair.Create(Rule(level.Key, groups), Setting(level.Value)))));
    }

    private static RuleGroup Group(string set) => RuleGroup.Named(set) ?? throw new AuditRulesInvalidException(set);

    private static string Rule(string rule, RuleGroups groups) => groups.Hold(rule) ? rule : throw new AuditRulesInvalidException(rule);

    private static RuleSetting Setting(string setting) => RuleSetting.Named(setting) ?? throw new AuditRulesInvalidException(setting);
}
