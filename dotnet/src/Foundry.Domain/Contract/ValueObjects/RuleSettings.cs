namespace Foundry.Domain.Contract;

/// <summary>The settings a team chose, by rule identifier (E1.18); the others keep the level of their rule.</summary>
public sealed class RuleSettings
{
    private readonly Dictionary<string, RuleSetting> values;

    public RuleSettings(IEnumerable<KeyValuePair<string, RuleSetting>> values)
    {
        this.values = new Dictionary<string, RuleSetting>(values);
    }

    public IReadOnlyDictionary<string, RuleSetting> Values => values;

    /// <summary>The setting of this rule: the team's, else its own level.</summary>
    public RuleSetting Of(IAuditRule rule) =>
        values.GetValueOrDefault(rule.Descriptor.Identity.Id) ?? RuleSetting.Of(rule.Level);
}
