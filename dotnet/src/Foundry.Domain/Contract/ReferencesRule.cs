namespace Foundry.Domain.Contract;

/// <summary>A local $ref whose pointer the contract does not declare (E1.9).</summary>
public sealed class ReferencesRule : IAuditRule
{
    private static readonly RuleDescriptor Identified = new(new RuleIdentity("audit.references", 1), RuleFamily.Validity);

    public RuleDescriptor Descriptor => Identified;

    public RuleLevel Level => RuleLevel.Error;

    public IReadOnlyList<Observation> Observe(ContractOutline contract) =>
        [.. contract.References().Unresolved().Select(reference => new Observation(FindingArguments.Of(reference.Target), Locations.Of(reference.Location)))];
}
