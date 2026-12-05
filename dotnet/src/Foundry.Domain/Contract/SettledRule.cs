namespace Foundry.Domain.Contract;

/// <summary>A rule and the setting a team gave it (E1.18).</summary>
public sealed record SettledRule(IAuditRule Rule, RuleSetting Setting)
{
    /// <summary>The findings of the rule at its setting's level; none when it is disabled.</summary>
    public IReadOnlyList<Finding> Audit(ContractOutline contract) =>
        Setting.Level is { } level
            ? [.. Rule.Observe(contract).Select(observation => new Finding(new RuleCitation(Rule.Descriptor, level), observation))]
            : [];

    public bool IsDisabled() => Setting == RuleSetting.Disabled;
}
