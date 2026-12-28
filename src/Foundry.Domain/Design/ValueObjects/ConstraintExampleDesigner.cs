namespace Foundry.Domain.Design;

/// <summary>
/// Designs the examples of a catalogue technique (E1.2, E1.12): for every scalar request field of every operation, one
/// example per value its algorithm designs, the rest of the request resolved as in the nominal example (PRD §9, E1.8),
/// the designed value traced to the technique. A valid value takes the nominal response, an invalid value the
/// declared validation error response. A field the algorithm finds nothing to vary is not covered; an invalid value
/// without a declared validation error response gives no example, never an invented one, and the field is reported not
/// covered when none of its values gives an example (E1.2). A value an earlier example already sends in the same request
/// gives no second one.
/// </summary>
public sealed record ConstraintExampleDesigner(ExampleLabel Label, IDesignAlgorithm Algorithm) : IExampleTechnique
{
    public ExampleDesign Design(ContractOperation operation, ValueResolution resolution) =>
        operation.NamedFields(Algorithm).Select(field => Design(operation, field, resolution))
            .Aggregate(ExampleDesign.None(), (designed, other) => designed.Plus(other));

    private ExampleDesign Design(ContractOperation operation, NamedField field, ValueResolution resolution)
    {
        IReadOnlyList<DesignedValue> values = Algorithm.Values(field.Field.Schema);
        if (values.Count == 0)
        {
            return Gap(operation, field, GapReason.NoConstraint);
        }

        ExampleDesign examples = ExampleDesign.Of(
            [.. values.Select(value => operation.ExampleWith(Label, field, value, resolution)).OfType<Example>()]);
        bool uncovered = examples.Examples.IsEmpty()
            && values.Any(value => !value.Valid()) && !operation.DeclaresValidationError();
        return uncovered ? Gap(operation, field, GapReason.NoErrorResponse) : examples;
    }

    private ExampleDesign Gap(ContractOperation operation, NamedField field, GapReason reason) =>
        new(new ExampleSet([]), [operation.Gap(Label, field.Field, reason)], []);
}
