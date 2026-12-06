namespace Foundry.Domain.Design;

/// <summary>The shape of a schema: its type and its members.</summary>
public sealed record SchemaStructure(SchemaType Type, SchemaMembers Members)
{
    /// <summary>An object, or an array whose items have a schema: a value made of its members' values.</summary>
    internal bool IsComposite() => Type.IsObject() || (Type.IsArray() && Members.Items is not null);

    internal IReadOnlyList<RequestField> BodyFields(FieldPath path) => Type.IsObject() ? Members.BodyFields(path) : [];

    /// <summary>The scalar fields an object of this structure always carries.</summary>
    internal IReadOnlyList<RequestField> RequiredBodyFields(FieldPath path) => Type.IsObject() ? Members.RequiredBodyFields(path) : [];

    internal bool IsScalar() => !Type.IsObject() && !Type.IsArray();

    internal bool IsNumeric() => Type.IsNumeric();

    /// <summary>The violations of its type and format.</summary>
    internal IEnumerable<ConstraintViolation> OwnViolations(FieldPath field) => Type.Violations(field);

    /// <summary>The violations of the constraints of its properties.</summary>
    internal IEnumerable<ConstraintViolation> MemberViolations(FieldPath field) => Members.Violations(field);
}
