namespace Foundry.Domain.Contract;

/// <summary>
/// A versioned set of audit rules, each at its level: « foundry v1 » for a team that chose nothing, « payments-team v3 »
/// for one that did (E1.9, E1.18). It audits an outline; pure.
/// </summary>
public sealed class Ruleset
{
    private static readonly RuleIdentity FoundryIdentity = new("foundry", 1);

    private readonly RuleIdentity identity;
    private readonly SettledRules rules;

    public Ruleset(RuleIdentity identity, SettledRules rules)
    {
        this.identity = identity;
        this.rules = rules;
    }

    /// <summary>These rules, each at its own level.</summary>
    public Ruleset(RuleIdentity identity, IEnumerable<IAuditRule> rules)
        : this(identity, new SettledRules([.. rules.Select(rule => new SettledRule(rule, RuleSetting.Of(rule.Level)))]))
    {
    }

    public RuleIdentity Identity => identity;

    public SettledRules Rules => rules;

    /// <summary>The ruleset of a team that chose nothing: <c>foundry v1</c>.</summary>
    public static Ruleset Foundry() => new(FoundryIdentity, RuleGroup.Foundry.Rules());

    /// <summary>The ruleset a team composed: its groups, its settings.</summary>
    public static Ruleset Of(RuleIdentity identity, RuleChoices choices) =>
        new(identity, new SettledRules([.. choices.Groups.Rules().Select(rule => new SettledRule(rule, choices.Settings.Of(rule)))]));

    public AuditReport Audit(ContractOutline contract) => new(new AuditedRuleset(identity, rules.Disabled()), rules.Audit(contract));
}
