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
    /// field left out (#626); <c>negative-required-query-&lt;parameter&gt;</c> when another negative already has it.
    /// </summary>
    internal static ExampleName OmittingParameter(string parameter, IReadOnlyCollection<string> others) => Omitting("query-", parameter, others);

    /// <summary>
    /// The name of the negative that leaves out a required header, as a parameter's; <c>negative-required-header-&lt;header&gt;</c>
    /// when another negative already has it (#965).
    /// </summary>
    internal static ExampleName OmittingHeader(string header, IReadOnlyCollection<string> others) => Omitting("header-", header, others);

    /// <summary>The name of the negative that leaves this out, prefixed by its place until no other negative has it.</summary>
    private static ExampleName Omitting(string place, string name, IReadOnlyCollection<string> others)
    {
        var free = Omitting(FieldPath.Of(name)).ExampleName();
        return others.Contains(free.Value) ? Omitting(place, place + name, others) : free;
    }

    /// <summary>The traces of a negative example: none for the field it violates.</summary>
    internal ValueTraces KeptFrom(ValueTraces traces) => traces.Without(Field.InRequestBody());

    /// <summary>The body of the negative example, from the nominal body.</summary>
    internal ExampleValue? ApplyTo(ExampleValue? nominalBody) =>
        Field.IsRoot() ? Violating.Value : (nominalBody ?? ExampleValue.EmptyObject).Replaced(Field, Violating.Value);
}
