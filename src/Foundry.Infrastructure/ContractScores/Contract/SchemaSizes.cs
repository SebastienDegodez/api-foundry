using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// How large the values of a schema are, measured without any of them: its fields, how many objects are nested, and the characters
/// of its JSON once every field is given, with one item in each list. A field that shows an example is as long as it, else as
/// long as the usual value of its type. A schema that holds itself is counted once; what a trapped contract nests or repeats
/// beyond any real one is not counted. The fields of the other side are left out: <c>readOnly</c> in a request, <c>writeOnly</c> in a response.
/// </summary>
internal sealed class SchemaSizes(Func<IOpenApiSchema, bool> isWithheld)
{
    /// <summary>How deep the schemas are followed.</summary>
    private const int Depth = 64;

    /// <summary>How many schemas are read for one body: many times those of the largest ones.</summary>
    private const int PerBody = 20_000;

    /// <summary>How many are read for all the bodies of a contract.</summary>
    private const int PerContract = 2_000_000;

    private static readonly JsonSerializerOptions AsSent = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly Dictionary<object, SchemaSize> known = new(ReferenceEqualityComparer.Instance);
    private readonly ToldOnce<JsonNode, int> written = new(value => DeclaredExamples.AsWritten(value)?.ToJsonString(AsSent).Length ?? "null".Length);
    private readonly HashSet<object> path = new(ReferenceEqualityComparer.Instance);
    private int left;
    private int leftInAll = PerContract;

    /// <summary>The size of the values of this schema, read once however many bodies refer to it.</summary>
    internal SchemaSize Of(IOpenApiSchema? schema)
    {
        if (schema is null)
        {
            return SchemaSize.OneField(SchemaSize.UsualText);
        }

        var declared = Declared(schema);
        if (!known.TryGetValue(declared, out var size))
        {
            var given = Math.Min(PerBody, leftInAll);
            left = given;
            size = Read(schema);
            leftInAll -= given - Math.Max(left, 0);
            known.Add(declared, size);
        }

        return size;
    }

    /// <summary>The characters of a value as an API sends it, without spaces.</summary>
    internal int Written(JsonNode value) => written.Of(value);

    private static object Declared(IOpenApiSchema schema) => (schema as OpenApiSchemaReference)?.Target ?? schema;

    private SchemaSize Read(IOpenApiSchema schema)
    {
        var declared = Declared(schema);
        if (left-- <= 0 || path.Count >= Depth || !path.Add(declared))
        {
            return SchemaSize.Nothing;
        }

        var size = Measured(schema);
        path.Remove(declared);
        return size;
    }

    private SchemaSize Measured(IOpenApiSchema schema)
    {
        var size = schema.Items is { } items ? Read(items).InAList() : Composed(schema);
        return Example(schema) is { } example ? size with { Characters = Written(example) } : size;
    }

    /// <summary>What a schema declares itself, what it takes from each it is made of, and the largest of those it chooses among; a field, when it has none of them.</summary>
    private SchemaSize Composed(IOpenApiSchema schema)
    {
        List<SchemaSize> parts =
        [
            .. Fields(schema),
            .. Told(schema.AllOf).Select(Read),
            .. new[] { schema.OneOf, schema.AnyOf }.Select(choices => Told(choices).Select(Read).MaxBy(choice => (choice.Fields, choice.Characters))).OfType<SchemaSize>(),
        ];
        return parts.Count == 0 ? SchemaSize.OneField(UsualLength(schema)) : parts.Aggregate((all, part) => all.With(part));
    }

    private IEnumerable<SchemaSize> Fields(IOpenApiSchema schema)
    {
        if (schema.Properties is { Count: > 0 } properties)
        {
            yield return properties.Where(property => property.Value is not null && !isWithheld(property.Value))
                .Aggregate(SchemaSize.Nothing, (all, property) => all.With(Read(property.Value).Named(property.Key))).InAnObject();
        }

        if (schema.AdditionalProperties is { } added && !DeclaredFields.SaysNothing(added))
        {
            yield return Read(added).Named("a key").InAnObject();
        }
    }

    /// <summary>The schemas that say something: one that only tells which fields are required adds none.</summary>
    private static IEnumerable<IOpenApiSchema> Told(IList<IOpenApiSchema>? schemas) => (schemas ?? []).Where(schema => !DeclaredFields.SaysNothing(schema));

    private static JsonNode? Example(IOpenApiSchema schema) =>
#pragma warning disable CS0618 // Example is deprecated in 3.1 for Examples: both are declared examples.
        schema.Example ?? schema.Examples?.FirstOrDefault(example => example is not null);
#pragma warning restore CS0618

    /// <summary>The characters of the usual value of a type, its quotes included.</summary>
    private static int UsualLength(IOpenApiSchema schema) => schema switch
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

/// <summary>How large a value is: its fields, how many objects are nested in it, itself included, and the characters of its JSON.</summary>
internal sealed record SchemaSize(int Fields, int Levels, long Characters)
{
    /// <summary>The characters of a text nothing describes.</summary>
    internal const int UsualText = 20;

    internal static readonly SchemaSize Nothing = new(0, 0, 0);

    internal static SchemaSize OneField(int characters) => new(1, 0, characters);

    internal SchemaSize With(SchemaSize other) => new(Fields + other.Fields, Math.Max(Levels, other.Levels), Characters + other.Characters);

    /// <summary>The same after its name: <c>"name":value,</c>.</summary>
    internal SchemaSize Named(string name) => this with { Characters = Characters + name.Length + 4 };

    internal SchemaSize InAnObject() => this with { Levels = Levels + 1, Characters = Characters + 2 };

    internal SchemaSize InAList() => this with { Characters = Characters + 2 };
}
