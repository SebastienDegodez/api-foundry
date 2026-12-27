namespace Foundry.Domain.Design;

/// <summary>
/// Resolves a field with the <see cref="ValueResolution"/>; a response field first reuses the value its request gave the
/// field of the same name, when its own schema accepts that value (E1.8). An object without a value of its own is made
/// of its properties' values, an array of its items' values. In required-only mode (E1.16) an object is always made of
/// its required properties only, and one that requires none is noted <c>NoRequiredField</c>. A required property no rank
/// resolves is never left out in silence: it takes what its contract alone gives, or is noted to complete
/// (<see cref="RequiredValues"/>); in a response, the status it answers is what gives an error's code. A required name
/// the object does not declare under its properties takes the value the contract's example gives it, or is noted to
/// complete; so is each element of a required array that no rank resolves.
/// </summary>
internal sealed class ValueComposer(ValueResolution resolution, ValueRecorder recorder)
{
    internal ExampleValue? Resolve(ValueField field) => Resolve(field, null);

    /// <summary>The body of a response of <paramref name="status"/>.</summary>
    internal ExampleValue? ResolveAnswer(ValueField field, string status) => Resolve(field, status);

    /// <summary>
    /// The text of a header: a scalar as it is, the elements of an array separated by commas, as OpenAPI writes them; none for
    /// an object, whose writing the contract chooses, for a value no header can carry, nor for an optional header in required-only mode (E1.16). A required
    /// header without text is noted to complete, never invented (#965).
    /// </summary>
    internal string? HeaderText(ValueField header, bool required)
    {
        if (!required && resolution.RequiredOnly())
        {
            return null;
        }

        var text = header.Schema.Type.IsObject() ? null : Written(Resolve(header));
        recorder.Sent(header.Path, text);
        if (text is null && required)
        {
            recorder.Note(header.Path, ValueNote.RequiredValueToComplete);
        }

        return text;
    }

    /// <summary>The value a technique sets at <paramref name="path"/>, traced to that technique.</summary>
    internal ExampleValue Designed(ValuePath path, ResolvedValue designed) => recorder.Replace(path, designed);

    /// <summary>The value already recorded at that path, with its origin.</summary>
    internal ResolvedValue? Recorded(ValuePath path) => recorder.Recorded([path]);

    /// <summary>The value of the request given again at <paramref name="path"/>, its origin kept, in place of the value and the notes there.</summary>
    internal ExampleValue GivenAgain(ValuePath path, ResolvedValue asked) => recorder.Settle(path, asked);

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
            resolution.Serve(parameter, value);
        }
    }

    /// <summary>A value the contract declares where no schema describes it.</summary>
    internal ExampleValue? Declared(ValuePath path, ExampleValue? declared) =>
        declared is null ? null : recorder.Record(path, new ResolvedValue(declared, ValueOrigin.Contract()));

    /// <summary>A value deduced from the contract alone, recorded with its origin and noted to review (E1.8, #625).</summary>
    internal void Deduced(ValuePath path, ResolvedValue deduced)
    {
        recorder.Record(path, deduced);
        recorder.Note(path, ValueNote.DeducedValueToReview);
    }

    internal ValueTraces Traces() => recorder.Traces();

    private static string? Written(ExampleValue? value)
    {
        var elements = value is null ? [] : JsonText.Elements(value) ?? [value];
        return elements.Count > 0 && elements.All(IsHeaderText) ? string.Join(',', elements.Select(ReplayedRequest.Text)) : null;
    }

    /// <summary>Whether a header can carry the value: neither an object, a list nor <c>null</c>, nor a text with a line break or another control character.</summary>
    private static bool IsHeaderText(ExampleValue value) =>
        value.Json[0] is not ('{' or '[' or 'n') && !ReplayedRequest.Text(value)!.Any(char.IsControl);

    private ResolvedValue? Requested(ValueField field)
    {
        var requested = recorder.Recorded(field.Path.RequestCounterparts());
        return requested is not null && field.Schema.Accepts(requested.Value) ? requested : null;
    }

    /// <summary>The value of a field; <paramref name="required"/> when its object requires it, so that no element of it is dropped in silence.</summary>
    private ExampleValue? Resolve(ValueField field, string? status, bool required = false)
    {
        var structure = field.Schema.Structure;
        var composedOnly = resolution.RequiredOnly() && structure.IsComposite();
        var resolved = composedOnly ? null : Requested(field) ?? resolution.Resolve(field);
        return resolved is not null ? recorder.Record(field.Path, resolved) : Composed(field, structure, status, required);
    }

    private ExampleValue? Composed(ValueField field, SchemaStructure structure, string? status, bool required)
    {
        if (structure.Type.IsObject())
        {
            return Object(field, structure.Members.Properties, status);
        }

        return structure.Type.IsArray() ? Array(field, structure.Members.Items, status, required) : null;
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
            .Concat(properties.RequiredUndeclared().Select(name => Undeclared(field, name, declared)))
            .OfType<string>();
        return new ExampleValue("{" + string.Join(",", members) + "}");
    }

    /// <summary>A property's member of the object, none when it has no value; a required one is completed or noted.</summary>
    private string? Member(ValueField field, Properties properties, string name, OrderedDictionary<string, ExampleValue>? declared, string? status)
    {
        var schema = properties.Schema(name);
        var property = schema is null ? null : field.Property(name, schema, declared?.GetValueOrDefault(name));
        var required = properties.Required().Contains(name);
        var value = property is null ? null : Resolve(property, status, required) ?? Completed(property, required, status);
        return value is null ? null : JsonText.Quoted(name) + ":" + value.Json;
    }

    /// <summary>A required member without schema: the value the contract's example gives it, else none, noted to complete.</summary>
    private string? Undeclared(ValueField field, string name, OrderedDictionary<string, ExampleValue>? declared)
    {
        var path = field.Path.Property(name);
        var value = Declared(path, declared?.GetValueOrDefault(name));
        if (value is null)
        {
            recorder.Note(path, ValueNote.RequiredValueToComplete);
            return null;
        }

        return JsonText.Quoted(name) + ":" + value.Json;
    }

    private ExampleValue? Completed(ValueField property, bool required, string? status) =>
        required ? resolution.Completed(property, status, recorder) : null;

    /// <summary>
    /// An array of its items' values: one per element of the declared example, else one; an empty array without item
    /// schema or item value. An element of a required array that has no value is noted to complete.
    /// </summary>
    private ExampleValue Array(ValueField field, SchemaSpecification? items, string? status, bool required)
    {
        var contractExample = ContractExample(field);
        var elements = contractExample is null ? null : JsonText.Elements(contractExample);
        IReadOnlyList<ExampleValue?> declared = elements is null ? [null] : [.. elements];
        var values = items is null
            ? []
            : Enumerable.Range(0, declared.Count)
                .Select(index => Element(field.Element(index, items, declared[index]), status, required))
                .OfType<ExampleValue>()
                .Select(value => value.Json);
        return new ExampleValue("[" + string.Join(",", values) + "]");
    }

    private ExampleValue? Element(ValueField element, string? status, bool required)
    {
        var value = Resolve(element, status);
        if (value is null && required)
        {
            recorder.Note(element.Path, ValueNote.RequiredValueToComplete);
        }

        return value;
    }

    /// <summary>
    /// The value the contract declares for a composite field, whose members or elements it gives: the enclosing
    /// declared example, else the schema's own.
    /// </summary>
    private static ExampleValue? ContractExample(ValueField field) => field.Enclosing ?? field.Schema.Declared.First();
}
