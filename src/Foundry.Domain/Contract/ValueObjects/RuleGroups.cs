namespace Foundry.Domain.Contract;

/// <summary>The groups of rules a team audits with (E1.18).</summary>
public sealed class RuleGroups
{
    private readonly IReadOnlyList<RuleGroup> values;

    public RuleGroups(IEnumerable<RuleGroup> values)
    {
        var chosen = values.ToHashSet();
        this.values = [.. RuleGroup.All.Where(chosen.Contains)];
    }

    /// <summary>The rules of the groups, group by group, in their order.</summary>
    public IReadOnlyList<IAuditRule> Rules() => [.. values.SelectMany(group => group.Rules())];

    /// <summary>Whether one of the groups holds the rule of this identifier.</summary>
    public bool Hold(string rule) => Rules().Any(candidate => candidate.Descriptor.Identity.Id == rule);
}
