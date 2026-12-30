namespace Foundry.Domain.Design;

/// <summary>
/// The answer of GraphQL a mock gives, whole: what the schema lets be empty and nothing gives a value to is <c>null</c>, as a
/// server would answer, instead of a missing field no client of GraphQL expects. A field that is never empty stays to complete.
/// </summary>
internal sealed class WholeAnswer
{
    private static readonly ExampleValue Empty = new("null");

    private readonly List<ValuePath> scalars = [];
    private readonly List<ValuePath> objects = [];

    /// <summary>The answer with its empty fields, each at its place in the order of the schema.</summary>
    internal ExampleValue Of(SchemaSpecification schema, ExampleValue answer) => Whole(schema, answer, ValuePath.ResponseBody());

    /// <summary>The traces with those of the empty fields: from the contract, to review where a value could be given.</summary>
    internal ValueTraces Traced(ValueTraces traces) => new(
        traces.Values.Concat(scalars.Concat(objects).Select(path => new ValueTrace(path, new ResolvedValue(Empty, ValueOrigin.Contract())))),
        traces.Notes.Where(note => !scalars.Contains(note.Path) && !objects.Contains(note.Path))
            .Concat(scalars.Select(path => new ValueNote(path, ValueNote.DeducedValueToReview))));

    private ExampleValue Whole(SchemaSpecification schema, ExampleValue value, ValuePath path)
    {
        if (schema.Type.IsArray() && schema.Structure.Members.Items is { } items && JsonText.Elements(value) is { } elements)
        {
            return new ExampleValue("[" + string.Join(',', elements.Select((element, index) => Whole(items, element, path.Element(index)).Json)) + "]");
        }

        return schema.Type.IsObject() && JsonText.Members(value) is { } members ? Object(schema, members, path) : value;
    }

    private ExampleValue Object(SchemaSpecification schema, OrderedDictionary<string, ExampleValue> members, ValuePath path)
    {
        var properties = schema.Structure.Members.Properties;
        if (properties.Names().Count == 0 && schema.Type.Declared.Nullable)
        {
            objects.Add(path);
            return Empty;
        }

        var written = properties.Names()
            .Select(name => (Name: name, Value: Member(properties.Schema(name)!, members.GetValueOrDefault(name), path.Property(name))))
            .Where(member => member.Value is not null);
        return new ExampleValue("{" + string.Join(',', written.Select(member => JsonText.Quoted(member.Name) + ":" + member.Value!.Json)) + "}");
    }

    private ExampleValue? Member(SchemaSpecification schema, ExampleValue? value, ValuePath path)
    {
        if (value is not null)
        {
            return Whole(schema, value, path);
        }

        if (!schema.Type.Declared.Nullable)
        {
            return null;
        }

        scalars.Add(path);
        return Empty;
    }
}
