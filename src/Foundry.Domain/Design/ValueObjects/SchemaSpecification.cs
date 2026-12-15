using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What the techniques read to resolve a value, to vary it and to violate a constraint; no parser type: the values
/// the schema declares, and its definition, its structure and the constraints on its values.
/// </summary>
public sealed record SchemaSpecification(DeclaredValues Declared, SchemaDefinition Definition)
{
    public SchemaSpecification(DeclaredValues declared, SchemaStructure structure, SchemaConstraints constraints)
        : this(declared, new SchemaDefinition(structure, constraints))
    {
    }

    /// <summary>A schema that declares no constraint on its values.</summary>
    public SchemaSpecification(DeclaredValues declared, SchemaStructure structure)
        : this(declared, structure, SchemaConstraints.None())
    {
    }

    /// <summary>Its type and its members.</summary>
    public SchemaStructure Structure => Definition.Structure;

    /// <summary>The constraints on its values.</summary>
    public SchemaConstraints Constraints => Definition.Constraints;

    internal SchemaType Type => Structure.Type;

    internal EnumeratedValues Enumeration => Declared.Enumeration;

    internal string? Format => Structure.Type.Format;

    internal string? Pattern => Constraints.Pattern;

    internal LengthRange Length => Constraints.Length;

    internal NumericRange Range => Constraints.Range;

    /// <summary>The names of its properties and of its items' properties, at any depth.</summary>
    internal IEnumerable<string> FieldNames()
    {
        var members = Structure.Members;
        return members.Properties.FieldNames().Concat(members.Items?.FieldNames() ?? []);
    }

    /// <summary>
    /// The value the schema itself declares, rank 1 of PRD §9: its example, then its first enumerated value. The
    /// values of an example are resolved by the <see cref="ValueResolution"/>; the catalogue algorithms read this
    /// one.
    /// </summary>
    internal ExampleValue? NominalValue() => Declared.First();

    /// <summary>The scalar fields of an object schema, under that path.</summary>
    internal IReadOnlyList<RequestField> BodyFields(FieldPath path) => Structure.BodyFields(path);

    /// <summary>The scalar fields of an object schema it always carries, under that path.</summary>
    internal IReadOnlyList<RequestField> RequiredBodyFields(FieldPath path) => Structure.RequiredBodyFields(path);

    /// <summary>
    /// The schema as the AI is told about a gap (E4.5): one JSON object of its type, format, pattern, bounds,
    /// lengths and <c>multipleOf</c>; never a value.
    /// </summary>
    public string Description() => SchemaDescription.Of(this);

    internal bool IsScalar() => Structure.IsScalar();

    /// <summary>
    /// Whether the schema accepts the value: its type, its enumeration, and for a number its range, for a text its
    /// known format, pattern and length.
    /// </summary>
    internal bool Accepts(ExampleValue value) =>
        Type.Admits(value) && Enumeration.Accepts(value) && SchemaAcceptance.ConstraintsAdmit(this, value);

    /// <summary>
    /// Whether, as the schema of an error body, it leaves that body to Problem Details: it declares no example and accepts
    /// the Problem Details, and it declares no property of its own unless its media type is <c>application/problem+json</c>
    /// (<paramref name="problemMedia"/>); a schema of its own (<c>{code, message}</c>) is kept.
    /// </summary>
    internal bool LeavesToProblemDetails(ExampleValue problem, bool problemMedia) =>
        NominalValue() is null && (problemMedia || Structure.Members.Properties.Names().Count == 0) && Accepts(problem);

    /// <summary>An integer or a number.</summary>
    internal bool IsNumeric() => Structure.IsNumeric();

    /// <summary>A string, or a schema that declares no type.</summary>
    internal bool IsText() => Structure.Type.IsText();

    internal UserPattern? CompiledPattern() => Constraints.CompiledPattern();

    /// <summary>One violation per constraint, walked from this field through its object properties in contract order (E1.17).</summary>
    internal IEnumerable<ConstraintViolation> Violations(FieldPath field) => OwnViolations(field).Concat(MemberViolations(field));

    internal bool IsBoolean() => Structure.Type.IsBoolean();

    /// <summary>Whether it declares the property <paramref name="name"/> as a boolean.</summary>
    internal bool DeclaresBoolean(string name) => Structure.Members.Properties.DeclaresBoolean(name);

    /// <summary>The violations of its own constraints: type, format, then pattern.</summary>
    internal IEnumerable<ConstraintViolation> OwnViolations(FieldPath field) =>
        Structure.OwnViolations(field).Concat(Constraints.Violations(field));

    internal IEnumerable<ConstraintViolation> MemberViolations(FieldPath field) => Structure.MemberViolations(field);

    /// <summary>
    /// A value of this schema the contract does not declare, for an error example of the response
    /// <paramref name="status"/>: a number <c>999&lt;status&gt;</c>, any other value the text
    /// <c>unknown-&lt;name&gt;-&lt;status&gt;</c>; the next candidate when the contract declares one.
    /// </summary>
    internal ExampleValue AbsentValue(string name, string status)
    {
        var numeric = Structure.IsNumeric();
        // Stryker disable once Linq : int.MaxValue attempts for a finite set of declared values, First never runs out
        return Enumerable.Range(0, int.MaxValue)
            .Select(attempt => numeric
                ? new ExampleValue("999" + status + (attempt == 0 ? string.Empty : attempt.ToString(System.Globalization.CultureInfo.InvariantCulture)))
                : ExampleValue.OfText("unknown-" + name + "-" + status + (attempt == 0 ? string.Empty : "-" + attempt.ToString(System.Globalization.CultureInfo.InvariantCulture))))
            .First(candidate => !Declared.Contains(candidate));
    }
}
