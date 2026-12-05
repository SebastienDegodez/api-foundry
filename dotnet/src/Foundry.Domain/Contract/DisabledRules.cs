using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// The rules a team disabled in a ruleset (E1.18): the audit says how many, so that nobody reads « no finding » as « no
/// defect ».
/// </summary>
public sealed record DisabledRules(ValueList<RuleIdentity> Values)
{
    public static DisabledRules None() => new([]);

    public int Count() => Values.Count;
}
