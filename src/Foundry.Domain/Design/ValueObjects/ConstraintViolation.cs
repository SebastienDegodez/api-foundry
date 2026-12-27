namespace Foundry.Domain.Design;

/// <summary>
/// One violation of a constraint of the request body (E1.17): the field, and the constraint with the violating value,
/// or none when the field is omitted (<c>required</c>).
/// </summary>
public sealed record ConstraintViolation(FieldPath Field, ViolatingValue Violating)
{
    internal static ConstraintViolation Replacing(FieldPath field, Constraint constraint, ExampleValue value) =>
        new(field, new ViolatingValue(constraint, value));

    internal static ConstraintViolation Omitting(FieldPath field) => new(field, new ViolatingValue(Constraint.Required, null));

    /// <summary>
    /// The name of its negative example: <c>negative-&lt;constraint&gt;-&lt;field&gt;</c>, or
    /// <c>negative-&lt;constraint&gt;</c> for the body itself.
    /// </summary>
    internal ExampleName ExampleName()
    {
        var name = "negative-" + Violating.ConstraintText();
        return new ExampleName(Field.IsRoot() ? name : name + "-" + Field.Text());
    }

    /// <summary>
    /// The name of the negative that leaves out a required parameter: <c>negative-required-&lt;parameter&gt;</c>, as a body
    /// field left out (#626).
    /// </summary>
    internal static ExampleName OmittingParameter(string parameter) => Omitting(FieldPath.Of(parameter)).ExampleName();

    /// <summary>
    /// The name of the negative that leaves out a required header, as a parameter's; <c>negative-required-header-&lt;header&gt;</c>
    /// when another negative already has it, prefixed again until no other one has it (#965).
    /// </summary>
    internal static ExampleName OmittingHeader(string header, IReadOnlyList<Example> others)
    {
        var name = OmittingParameter(header);
        return others.Any(other => other.Name() == name.Value) ? OmittingHeader("header-" + header, others) : name;
    }

    /// <summary>The traces of a negative example: none for the field it violates.</summary>
    internal ValueTraces KeptFrom(ValueTraces traces) => traces.Without(Field.InRequestBody());

    /// <summary>The body of the negative example, from the nominal body.</summary>
    internal ExampleValue? ApplyTo(ExampleValue? nominalBody) =>
        Field.IsRoot() ? Violating.Value : (nominalBody ?? ExampleValue.EmptyObject).Replaced(Field, Violating.Value);
}
