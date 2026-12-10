namespace Foundry.Domain.Design;

/// <summary>
/// Resolves a field with the <see cref="ValueResolution"/>; a response field first reuses the value its request gave the
/// field of the same name, when its own schema accepts that value (E1.8). An object without a value of its own is made
/// of its properties' values, an array of its items' values. In required-only mode (E1.16) an object is always made of
/// its required properties only, and one that requires none is noted <c>NoRequiredField</c>. A required property no rank
/// resolves is never left out in silence: it takes what its contract alone gives, or is noted to complete
/// (<see cref="RequiredValues"/>); in a response, the status it answers is what gives an error's code.
/// </summary>
internal sealed class ValueComposer(ValueResolution resolution, ValueRecorder recorder)
{
    internal ExampleValue? Resolve(ValueField field) => Resolve(field, null);

    /// <summary>The body of a response of <paramref name="status"/>.</summary>
    internal ExampleValue? ResolveAnswer(ValueField field, string status) => Resolve(field, status);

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

    /// <summary>The values an example the contract declares already gives a path parameter: no other example takes them (PRD §5).</summary>
    internal void Served(ValueField parameter, IReadOnlyList<ExampleValue> served)
    {
        foreach (var value in served)
        {
            resolution.Take(parameter, value);
        }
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

    private ExampleValue? Resolve(ValueField field, string? status)
    {
        var structure = field.Schema.Structure;
        var composedOnly = resolution.RequiredOnly() && structure.IsComposite();
        var resolved = composedOnly ? null : Requested(field) ?? resolution.Resolve(field);
        return resolved is not null ? recorder.Record(field.Path, resolved) : Composed(field, structure, status);
    }

    private ExampleValue? Composed(ValueField field, SchemaStructure structure, string? status)
    {
        if (structure.Type.IsObject())
        {
            return Object(field, structure.Members.Properties, status);
        }

        return structure.Type.IsArray() ? Array(field, structure.Members.Items, status) : null;
    }

    private ExampleValue Object(ValueField field, Properties properties, string? status)
    {
        var names = resolution.RequiredOnly() ? properties.Required() : properties.Names();
        if (names.Count == 0 && resolution.RequiredOnly())
        {
            recorder.Note(field.Path, ValueNote.NoRequiredField);
        }

        var contractExample = ContractExample(field);
        var declared = contractExample is null ? null : JsonText.Members(contractExample);
        var members = names
            .Select(name => Member(field, properties, name, declared, status))
            .OfType<string>();
        return new ExampleValue("{" + string.Join(",", members) + "}");
    }

    /// <summary>A property's member of the object, none when it has no value; a required one is completed or noted.</summary>
    private string? Member(ValueField field, Properties properties, string name, OrderedDictionary<string, ExampleValue>? declared, string? status)
    {
        var schema = properties.Schema(name);
        var property = schema is null ? null : field.Property(name, schema, declared?.GetValueOrDefault(name));
        var value = property is null ? null : Resolve(property, status) ?? Completed(property, properties, status);
        return value is null ? null : JsonText.Quoted(name) + ":" + value.Json;
    }

    private ExampleValue? Completed(ValueField property, Properties properties, string? status) =>
        properties.Required().Contains(property.Name) ? resolution.Completed(property, status, recorder) : null;

    /// <summary>
    /// An array of its items' values: one per element of the declared example, else one; an empty array without item
    /// schema or item value.
    /// </summary>
    private ExampleValue Array(ValueField field, SchemaSpecification? items, string? status)
    {
        var contractExample = ContractExample(field);
        var elements = contractExample is null ? null : JsonText.Elements(contractExample);
        IReadOnlyList<ExampleValue?> declared = elements is null ? [null] : [.. elements];
        var values = items is null
            ? []
            : Enumerable.Range(0, declared.Count)
                .Select(index => Resolve(field.Element(index, items, declared[index]), status))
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
