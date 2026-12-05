namespace Foundry.Domain.Contract;

/// <summary>A name a contract writes in more than one spelling (E1.9).</summary>
public sealed class NamingRule : IAuditRule
{
    public RuleDescriptor Descriptor => new(new RuleIdentity("audit.naming", 1), RuleFamily.Naming);

    public RuleLevel Level => RuleLevel.Warning;

    public IReadOnlyList<Observation> Observe(ContractOutline contract) =>
        [.. contract.Names().Conflicts().Select(conflict => new Observation(FindingArguments.Of(conflict.Joined()), conflict.Locations()))];
}
