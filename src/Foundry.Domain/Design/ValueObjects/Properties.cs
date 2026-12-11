namespace Foundry.Domain.Design;

/// <summary>
/// The properties of an object schema by name, in contract order, the names the object requires and what it says of the
/// members it does not declare.
/// </summary>
public sealed class Properties
{
    private readonly OrderedDictionary<string, SchemaSpecification> byName;
    private readonly MemberNames names;

    /// <summary>Properties of which the object requires none.</summary>
    public Properties(IEnumerable<KeyValuePair<string, SchemaSpecification>> byName)
        : this(byName, [])
    {
    }

    /// <summary>
    /// The properties by name and the names the object requires (E1.16); a required name the object does not declare
    /// is ignored.
    /// </summary>
    public Properties(IEnumerable<KeyValuePair<string, SchemaSpecification>> byName, IEnumerable<string> required)
        : this(byName, required, AdditionalProperties.Unspecified())
    {
    }

    /// <summary>The properties by name, the names the object requires and what its <c>additionalProperties</c> says.</summary>
    public Properties(IEnumerable<KeyValuePair<string, SchemaSpecification>> byName, IEnumerable<string> required, AdditionalProperties additional)
    {
        this.byName = OrderedMaps.Copy(byName);
        names = new MemberNames([.. required], additional);
    }

    public static Properties None() => new([]);

    /// <summary>Whether it declares the property <paramref name="name"/> as a boolean.</summary>
    internal bool DeclaresBoolean(string name) => Schema(name)?.IsBoolean() == true;

    /// <summary>The names of the properties, in contract order.</summary>
    internal IReadOnlyList<string> Names() => [.. byName.Keys];

    /// <summary>The names of the required properties, in contract order.</summary>
    internal IReadOnlyList<string> Required() => [.. byName.Keys.Where(names.Required.Contains)];

    /// <summary>The names the object requires without declaring them under its properties, in the order it requires them.</summary>
    internal IReadOnlyList<string> RequiredUndeclared() => [.. names.Required.Where(name => !byName.ContainsKey(name)).Distinct()];

    /// <summary>Whether a member the object does not declare diverges from it (<see cref="AdditionalProperties"/>).</summary>
    internal bool Closed() => names.Additional.Closes(byName.Count != 0);

    internal IEnumerable<string> FieldNames() =>
        byName.SelectMany(property => property.Value.FieldNames().Prepend(property.Key));

    internal SchemaSpecification? Schema(string name) => byName.GetValueOrDefault(name);

    /// <summary>The scalar properties, and those of nested objects, under that path.</summary>
    internal IReadOnlyList<RequestField> BodyFields(FieldPath path) =>
        [.. byName.SelectMany(property => Fields(path.Child(property.Key), property.Value))];

    /// <summary>
    /// For each property in contract order: the violations of its own constraints, its omission when required, then
    /// the violations of its own properties.
    /// </summary>
    internal IEnumerable<ConstraintViolation> Violations(FieldPath obj) =>
        byName.SelectMany(property => PropertyViolations(obj.Child(property.Key), property.Key, property.Value));

    /// <summary>
    /// The scalar properties a body under that path always carries: those the object requires, and those of the
    /// nested objects it requires (E2.16).
    /// </summary>
    internal IReadOnlyList<RequestField> RequiredBodyFields(FieldPath path) =>
    [
        .. byName.Where(property => names.Required.Contains(property.Key))
            .SelectMany(property => RequiredFields(path.Child(property.Key), property.Value)),
    ];

    private IEnumerable<ConstraintViolation> PropertyViolations(FieldPath field, string name, SchemaSpecification schema)
    {
        IEnumerable<ConstraintViolation> omission = names.Required.Contains(name) ? [ConstraintViolation.Omitting(field)] : [];
        return schema.OwnViolations(field).Concat(omission).Concat(schema.MemberViolations(field));
    }

    private static IReadOnlyList<RequestField> RequiredFields(FieldPath path, SchemaSpecification schema) =>
        schema.IsScalar() ? [new RequestField(FieldLocation.Body, path, schema)] : schema.RequiredBodyFields(path);

    private static IReadOnlyList<RequestField> Fields(FieldPath path, SchemaSpecification schema) =>
        schema.IsScalar() ? [new RequestField(FieldLocation.Body, path, schema)] : schema.BodyFields(path);

    /// <summary>What the object says of the names of its members: those it requires, and those it does not declare.</summary>
    private sealed record MemberNames(IReadOnlyList<string> Required, AdditionalProperties Additional);
}
