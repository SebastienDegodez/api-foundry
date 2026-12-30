using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.OpenApi;
using Microsoft.OpenApi;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// How large the values of a schema are, measured without any of them: its fields, how many objects are nested, and the characters
/// of its JSON once every field is given, with one item in each list. A field that shows an example is as long as it, else as
/// long as the usual value of its type. A schema that holds itself is counted once. The fields of the other side are left out:
/// <c>readOnly</c> in a request, <c>writeOnly</c> in a response.
/// </summary>
internal sealed class SchemaSizes(Func<IOpenApiSchema, bool> isWithheld)
{
    /// <summary>How deep the schemas are followed: far beyond any real one.</summary>
    private const int Depth = 64;

    /// <summary>What is read for all the bodies of a contract, in schemas, properties and values: many times those of the largest ones.</summary>
    private const int PerContract = 1_000_000;

    private static readonly JsonSerializerOptions AsSent = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The sizes of the bodies, and those of the schemas that are the same wherever one starts.</summary>
    private readonly Dictionary<object, SchemaSize> bodies = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<object, SchemaSize> known = new(ReferenceEqualityComparer.Instance);
    private readonly ToldOnce<JsonNode, int> written = new(value => WrittenNulls.In(value)?.ToJsonString(AsSent).Length ?? "null".Length);
    private readonly HashSet<object> path = new(ReferenceEqualityComparer.Instance);
    private int left = PerContract;

    /// <summary>What the body being read led to; and whether a schema was met again inside itself: the sizes then depend on where one starts, and serve no other body.</summary>
    private readonly Dictionary<object, SchemaSize> reached = new(ReferenceEqualityComparer.Instance);
    private bool cut;

    /// <summary>The size of the values of this schema, read once however many bodies refer to it.</summary>
    internal SchemaSize Of(IOpenApiSchema? schema)
    {
        if (schema is null)
        {
            return SchemaSize.OneField(SchemaSize.UsualText);
        }

        var body = Declared(schema);
        if (bodies.TryGetValue(body, out var before))
        {
            return before;
        }

        reached.Clear();
        cut = false;
        var size = Read(schema);
        bodies.Add(body, size);
        foreach (var (part, partSize) in cut ? [] : reached.AsEnumerable())
        {
            known.TryAdd(part, partSize);
        }

        return size;
    }

    /// <summary>The characters of a value as an API sends it, without spaces.</summary>
    internal int Written(JsonNode value) => written.Of(value);

    private static object Declared(IOpenApiSchema schema) => (schema as OpenApiSchemaReference)?.Target ?? schema;

    private SchemaSize Read(IOpenApiSchema schema)
    {
        var declared = Declared(schema);
        if (known.TryGetValue(declared, out var size) || reached.TryGetValue(declared, out size))
        {
            return size;
        }

        if (left <= 0 || path.Count >= Depth || !path.Add(declared))
        {
            cut = true;
            return SchemaSize.Nothing;
        }

        size = Measured(schema);
        path.Remove(declared);
        reached.Add(declared, size);
        return size;
    }

    private SchemaSize Measured(IOpenApiSchema schema)
    {
        var parts = SchemaParts.Of(schema);
        left -= parts.Sum(part => 1 + (part.Properties?.Count ?? 0) + (part.Enum?.Count ?? 0));
        var size = parts.Select(part => part.Items).FirstOrDefault(items => items is not null) is { } items ? Read(items).InAList() : Composed(parts);
        return parts.Select(Example).FirstOrDefault(example => example is not null) is { } shown ? size with { Characters = Written(shown) } : size;
    }

    /// <summary>The fields of all the parts, each name once as the first of them tells it, and the largest of what each part lets one choose; a single field, when there is neither.</summary>
    private SchemaSize Composed(IReadOnlyList<IOpenApiSchema> parts)
    {
        var properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal);
        foreach (var (name, property) in parts.SelectMany(part => part.Properties ?? new Dictionary<string, IOpenApiSchema>()).Where(property => property.Value is not null))
        {
            properties.TryAdd(name, property);
        }

        List<SchemaSize> sizes =
        [
            .. properties.Count == 0 ? [] : new[] { Fields(properties) },
            .. parts.Select(part => part.AdditionalProperties).Where(added => !DeclaredFields.SaysNothing(added)).Select(added => Read(added!).Named("a key").InAnObject()),
            .. parts.SelectMany(part => new[] { part.OneOf, part.AnyOf }).Select(Chosen).OfType<SchemaSize>(),
        ];
        return sizes.Count == 0 ? SchemaSize.OneField(UsualLength(parts)) : sizes.Aggregate((all, size) => all.With(size));
    }

    private SchemaSize Fields(Dictionary<string, IOpenApiSchema> properties) => properties.Where(property => !isWithheld(property.Value))
        .Aggregate(SchemaSize.Nothing, (all, property) => all.With(Read(property.Value).Named(property.Key))).InAnObject();

    /// <summary>The largest of the choices that say something: one that only tells which fields are required adds none.</summary>
    private SchemaSize? Chosen(IList<IOpenApiSchema>? choices)
    {
        List<SchemaSize> sizes = [.. (choices ?? []).Where(choice => !DeclaredFields.SaysNothing(choice)).Select(Read)];
        return sizes.Count == 0 ? null : sizes.Aggregate((largest, size) => largest.OrLarger(size));
    }

    private static JsonNode? Example(IOpenApiSchema schema) =>
#pragma warning disable CS0618 // Example is deprecated in 3.1 for Examples: both are declared examples.
        schema.Example ?? schema.Examples?.FirstOrDefault(example => example is not null);
#pragma warning restore CS0618

    /// <summary>The characters of the usual value of the first part that tells its type, its quotes included.</summary>
    private static int UsualLength(IReadOnlyList<IOpenApiSchema> parts) => parts.FirstOrDefault(part => part.Type is not null || part.Enum?.Count > 0) switch
    {
        { Enum: { Count: > 0 } values } => values.Max(value => value?.ToString().Length ?? 0) + 2,
        { Type: { } type } when type.HasFlag(JsonSchemaType.Boolean) => 5,
        { Type: { } type } when type.HasFlag(JsonSchemaType.Integer) || type.HasFlag(JsonSchemaType.Number) => 4,
        { Format: "date-time" } => 22,
        { Format: "date" } => 12,
        { Format: "uuid" } => 38,
        { Format: "uri" } => 42,
        _ => SchemaSize.UsualText,
    };
}

/// <summary>A schema and all those it is made of (<c>allOf</c>), at any depth, each once.</summary>
internal static class SchemaParts
{
    /// <summary>How many are read: far more than any real schema is made of.</summary>
    private const int Most = 100;

    internal static IReadOnlyList<IOpenApiSchema> Of(IOpenApiSchema schema)
    {
        List<IOpenApiSchema> parts = [schema];
        var met = new HashSet<object>(ReferenceEqualityComparer.Instance) { Declared(schema) };
        for (var read = 0; read < parts.Count; read++)
        {
            parts.AddRange((parts[read].AllOf ?? []).Where(part => part is not null && met.Count < Most && met.Add(Declared(part))));
        }

        return parts;
    }

    private static object Declared(IOpenApiSchema schema) => (schema as OpenApiSchemaReference)?.Target ?? schema;
}

/// <summary>How large a value is: its fields, how many objects are nested in it, itself included, and the characters of its JSON.</summary>
internal sealed record SchemaSize(int Fields, int Levels, long Characters)
{
    /// <summary>The characters of a text nothing describes.</summary>
    internal const int UsualText = 20;

    /// <summary>Where the counts stop: a schema that holds the next one twice, forty times, has no useful size.</summary>
    private const int MostFields = 1_000_000;
    private const long MostCharacters = 1_000_000_000;

    internal static readonly SchemaSize Nothing = new(0, 0, 0);

    internal static SchemaSize OneField(int characters) => new(1, 0, characters);

    internal SchemaSize With(SchemaSize other) => new(
        Math.Min(Fields + other.Fields, MostFields), Math.Max(Levels, other.Levels), Math.Min(Characters + other.Characters, MostCharacters));

    /// <summary>The most of each: a caller may take either.</summary>
    internal SchemaSize OrLarger(SchemaSize other) => new(Math.Max(Fields, other.Fields), Math.Max(Levels, other.Levels), Math.Max(Characters, other.Characters));

    /// <summary>The same after its name: <c>"name":value,</c>.</summary>
    internal SchemaSize Named(string name) => this with { Characters = Characters + name.Length + 4 };

    internal SchemaSize InAnObject() => this with { Levels = Levels + 1, Characters = Characters + 2 };

    internal SchemaSize InAList() => this with { Characters = Characters + 2 };
}
