using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What the example of a step of an existing Arazzo must hold (E3.8): the values the earlier steps propagate to its
/// parameters and the values its criteria ask of its success body.
/// </summary>
internal sealed record StepRequirements(ValueList<PropagatedValue> Values, ValueList<FieldCriterion> Criteria)
{
    /// <summary>
    /// Whether the example's parameters hold every propagated value, as text: Microcks dispatches on the text of a path
    /// (<c>007</c> is not <c>7</c>).
    /// </summary>
    internal bool PropagatedTo(NamedExample example) =>
        Values.All(value => value.Value() == example.Scalars.Parameters.GetValueOrDefault(value.Parameter));

    /// <summary>Whether the example holds every propagated value and every criterion.</summary>
    internal bool HeldBy(NamedExample example) =>
        PropagatedTo(example)
        && Criteria.All(criterion => criterion.AnsweredBy(example.Scalars.Body.GetValueOrDefault(criterion.Pointer())));

    /// <summary>
    /// The field of the first criterion the example answers with another value: a criterion its schema refused, as no
    /// other source outranks it.
    /// </summary>
    internal string? RefusedBy(NamedExample example) =>
        Criteria.Where(criterion => example.Scalars.Body.ContainsKey(criterion.Pointer()))
            .Where(criterion => !criterion.AnsweredBy(example.Scalars.Body[criterion.Pointer()]))
            .Select(criterion => criterion.Field).FirstOrDefault();

    /// <summary>The values a new example takes, by field name.</summary>
    internal PropagatedValues Source()
    {
        var sources = new OrderedDictionary<string, PropagatedSource>();
        foreach (var value in Values)
        {
            sources[value.Parameter] = value.Source;
        }

        foreach (var criterion in Criteria)
        {
            sources[criterion.Field] = new PropagatedSource(criterion.Condition(), criterion.Value);
        }

        return new PropagatedValues(sources);
    }
}
