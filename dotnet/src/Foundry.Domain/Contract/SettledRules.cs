using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The rules of a ruleset, each with its setting, in audit order (E1.18).</summary>
public sealed record SettledRules(ValueList<SettledRule> Values)
{
    public Findings Audit(ContractOutline contract) => new([.. Values.SelectMany(rule => rule.Audit(contract))]);

    public DisabledRules Disabled() =>
        new([.. Values.Where(rule => rule.IsDisabled()).Select(rule => rule.Rule.Descriptor.Identity)]);
}
