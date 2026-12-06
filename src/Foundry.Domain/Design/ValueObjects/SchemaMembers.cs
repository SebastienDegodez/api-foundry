namespace Foundry.Domain.Design;

/// <summary>The members of a schema: the properties of an object, the items of an array.</summary>
public sealed record SchemaMembers(Properties Properties, SchemaSpecification? Items)
{
    public static SchemaMembers None() => new(Properties.None(), null);

    internal IReadOnlyList<RequestField> BodyFields(FieldPath path) => Properties.BodyFields(path);

    /// <summary>The scalar properties it always carries, nested ones included.</summary>
    internal IReadOnlyList<RequestField> RequiredBodyFields(FieldPath path) => Properties.RequiredBodyFields(path);

    /// <summary>The violations of its properties; array items are not walked.</summary>
    internal IEnumerable<ConstraintViolation> Violations(FieldPath field) => Properties.Violations(field);
}
