namespace Foundry.Domain.Design;

/// <summary>
/// Resolves a field with the <see cref="ValueResolution"/>; a response field first reuses the value its request gave the
/// field of the same name, when its own schema accepts that value (E1.8). An object without a value of its own is made
/// of its properties' values, an array of its items' values. In required-only mode (E1.16) an object is always made of
/// its required properties only, and one that requires none is noted <c>NoRequiredField</c>.
/// </summary>
internal sealed class ValueComposer(ValueResolution resolution, ValueRecorder recorder)
{
    internal ExampleValue? Resolve(ValueField field)
    {
        var structure = field.Schema.Structure;
        var composedOnly = resolution.RequiredOnly() && structure.IsComposite();
        var resolved = composedOnly ? null : Requested(field) ?? resolution.Resolve(field);
        return resolved is not null ? recorder.Record(field.Path, resolved) : Composed(field, structure);
    }

    /// <summary>The value a technique sets at <paramref name="path"/>, traced to that technique.</summary>
    internal ExampleValue Designed(ValuePath path, ResolvedValue designed) => recorder.Replace(path, designed);

    /// <summary>
    /// The value a technique sets on a parameter, traced to that technique and, for a path parameter, taken from the
    /// other examples of its operation (PRD §5).
    /// </summary>
    internal ExampleValue Designed(ValueField parameter, ResolvedValue designed)
    {
        resolution.Take(parameter, designed.Value);
        return recorder.Replace(parameter.Path, designed);
    }

    /// <summary>A value the contract declares where no schema describes it.</summary>
    internal ExampleValue? Declared(ValuePath path, ExampleValue? declared) =>
        declared is null ? null : recorder.Record(path, new ResolvedValue(declared, ValueOrigin.Contract()));

    internal ValueTraces Traces() => recorder.Traces();

    private ResolvedValue? Requested(ValueField field)
    {
        var requested = recorder.Recorded(field.Path.RequestCounterparts());
        return requested is not null && field.Schema.Accepts(requested.Value) ? requested : null;
    }

    private ExampleValue? Composed(ValueField field, SchemaStructure structure)
    {
        if (structure.Type.IsObject())
        {
            return Object(field, structure.Members.Properties);
        }

        return structure.Type.IsArray() ? Array(field, structure.Members.Items) : null;
    }

    private ExampleValue Object(ValueField field, Properties properties)
    {
        var names = resolution.RequiredOnly() ? properties.Required() : properties.Names();
        if (names.Count == 0 && resolution.RequiredOnly())
        {
            recorder.Note(field.Path, ValueNote.NoRequiredField);
        }

        var contractExample = ContractExample(field);
        var declared = contractExample is null ? null : JsonText.Members(contractExample);
        var members = names
            .Select(name => Member(field, properties, name, declared))
            .OfType<string>();
        return new ExampleValue("{" + string.Join(",", members) + "}");
    }

    private string? Member(ValueField field, Properties properties, string name, OrderedDictionary<string, ExampleValue>? declared)
    {
        var schema = properties.Schema(name);
        var value = schema is null ? null : Resolve(field.Property(name, schema, declared?.GetValueOrDefault(name)));
        return value is null ? null : JsonText.Quoted(name) + ":" + value.Json;
    }

    /// <summary>
    /// An array of its items' values: one per element of the declared example, else one; an empty array without item
    /// schema or item value.
    /// </summary>
    private ExampleValue Array(ValueField field, SchemaSpecification? items)
    {
        var contractExample = ContractExample(field);
        var elements = contractExample is null ? null : JsonText.Elements(contractExample);
        IReadOnlyList<ExampleValue?> declared = elements is null ? [null] : [.. elements];
        var values = items is null
            ? []
            : Enumerable.Range(0, declared.Count)
                .Select(index => Resolve(field.Element(index, items, declared[index])))
                .OfType<ExampleValue>()
                .Select(value => value.Json);
        return new ExampleValue("[" + string.Join(",", values) + "]");
    }

    /// <summary>
    /// The value the contract declares for a composite field, whose members or elements it gives: the enclosing
    /// declared example, else the schema's own.
    /// </summary>
    private static ExampleValue? ContractExample(ValueField field) => field.Enclosing ?? field.Schema.Declared.First();
}
