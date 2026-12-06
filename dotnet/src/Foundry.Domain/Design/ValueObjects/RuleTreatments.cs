namespace Foundry.Domain.Design;

/// <summary>
/// The treatment a team sets for some rules of the catalogue (E2.6); a rule it does not set requires a decision when it
/// is an error, and is signalled otherwise.
/// </summary>
public sealed record RuleTreatments
{
    public RuleTreatments(IReadOnlyDictionary<DivergenceRule, RuleTreatment> values)
    {
        Values = new Dictionary<DivergenceRule, RuleTreatment>(values);
    }

    public IReadOnlyDictionary<DivergenceRule, RuleTreatment> Values { get; }

    public static RuleTreatments Standard() => new(new Dictionary<DivergenceRule, RuleTreatment>());

    /// <summary>The treatment of this rule.</summary>
    public RuleTreatment Of(DivergenceRule rule) => Values.GetValueOrDefault(rule, RuleTreatmentExtensions.Standard(rule));

    public bool Equals(RuleTreatments? other) => other is not null && OrderedMaps.SameEntries(Values, other.Values);

    public override int GetHashCode() => OrderedMaps.EntriesHash(Values);
}
