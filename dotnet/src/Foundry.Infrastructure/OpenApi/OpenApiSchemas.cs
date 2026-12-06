using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// Translates the OpenAPI model's parameters, request bodies, responses and schemas into the design's value objects; every
/// example value becomes JSON text. The library resolves the local references; this follows them, a schema that contains
/// itself once, and merges <c>allOf</c> into one schema. A reference to nothing reads as an untyped schema.
/// </summary>
internal sealed class OpenApiSchemas
{
    private const string DeclaredExample = "example";
    private const string Path = "path";
    private const string Query = "query";

    /// <summary>The types a schema can name, in the order one is chosen when it names several (3.1).</summary>
    private static readonly (JsonSchemaType Type, string Name)[] TypeNames =
    [
        (JsonSchemaType.String, "string"),
        (JsonSchemaType.Integer, "integer"),
        (JsonSchemaType.Number, "number"),
        (JsonSchemaType.Boolean, "boolean"),
        (JsonSchemaType.Array, "array"),
        (JsonSchemaType.Object, "object"),
    ];

    private static readonly JsonWriterOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly Dictionary<(string Reference, int Left), Mapping> remembered = [];
    private int mapped;

    internal RequestSpecification Request(IList<IOpenApiParameter>? pathParameters, IList<IOpenApiParameter>? operationParameters, IOpenApiRequestBody? body) =>
        new(Parameters(pathParameters, operationParameters), RequestBody(body));

    /// <summary>
    /// The path and query parameters an example gives values to, by name, as Microcks reads them: an operation's parameter
    /// replaces its path item's of the same name and place, a header or a cookie is no example parameter, and a query
    /// parameter named as a path parameter gives way to it.
    /// </summary>
    private ParameterSpecifications Parameters(IList<IOpenApiParameter>? pathParameters, IList<IOpenApiParameter>? operationParameters)
    {
        var byPlace = new OrderedDictionary<string, IOpenApiParameter>();
        foreach (var parameter in (pathParameters ?? []).Concat(operationParameters ?? []).Where(parameter => parameter.Name is not null && IsExamplePlace(Place(parameter))))
        {
            byPlace[Place(parameter) + " " + parameter.Name] = parameter;
        }

        var parameters = new OrderedDictionary<string, SchemaSpecification>();
        foreach (var place in new[] { Path, Query })
        {
            foreach (var parameter in byPlace.Values.Where(parameter => Place(parameter) == place && !parameters.ContainsKey(parameter.Name!)))
            {
                if (Schema(parameter.Schema, DeclaredOf(parameter.Example, parameter.Examples), 0) is { } schema)
                {
                    parameters[parameter.Name!] = schema;
                }
            }
        }

        return new ParameterSpecifications(parameters);
    }

    private static bool IsExamplePlace(string place) => place is Path or Query;

    /// <summary>Where a parameter sits; a parameter that says nothing is read as a query.</summary>
    private static string Place(IOpenApiParameter parameter) => parameter.In switch
    {
        ParameterLocation.Path => Path,
        ParameterLocation.Header => "header",
        ParameterLocation.Cookie => "cookie",
        _ => Query,
    };

    private SchemaSpecification? RequestBody(IOpenApiRequestBody? body) =>
        body?.Content?.FirstOrDefault().Value is { } media ? Schema(media.Schema, DeclaredOf(media.Example, media.Examples), 0) : null;

    /// <summary>The responses an operation declares, in contract order, and the names of the headers each status declares (E2.9).</summary>
    internal ResponseSpecifications Responses(OpenApiResponses? responses)
    {
        var declared = responses ?? [];
        var headers = declared.ToDictionary(
            response => response.Key,
            response => (IReadOnlyList<string>)[.. response.Value.Headers?.Keys ?? []]);
        return new ResponseSpecifications([.. declared.Select(response => Response(response.Key, response.Value))], new DeclaredHeaders(headers));
    }

    private ResponseSpecification Response(string status, IOpenApiResponse response) =>
        new(
            status,
            response.Content?.FirstOrDefault() is { Value: not null } first ? Content(first) : null,
            [.. (response.Content?.Keys ?? []).Select(type => new MediaType(type))]);

    private DeclaredContent Content(KeyValuePair<string, OpenApiMediaType> media) =>
        new(new MediaType(media.Key), new BodySpecification(Schema(media.Value.Schema, null, 0), DeclaredExamples(media.Value)));

    private static DeclaredExamples DeclaredExamples(OpenApiMediaType media)
    {
        var examples = new Dictionary<string, ExampleValue>();
        if (Json(media.Example) is { } single)
        {
            examples[DeclaredExample] = single;
        }

        foreach (var named in media.Examples ?? new Dictionary<string, IOpenApiExample>())
        {
            examples[named.Key] = JsonValue(named.Value.Value);
        }

        return new DeclaredExamples(examples);
    }

    private static ExampleValue? DeclaredOf(JsonNode? example, IDictionary<string, IOpenApiExample>? named) =>
        Json(example) ?? (named?.Values.FirstOrDefault()?.Value is { } first ? JsonValue(first) : null);

    private SchemaSpecification? Schema(IOpenApiSchema? schema, ExampleValue? declaredExample, int levels) =>
        Map(schema, declaredExample, levels, ReadingLimits.NestedReferences, null)?.Spec;

    /// <summary>
    /// A schema, as the design sees it, and how many nodes it unrolls to. A reference is followed through at most
    /// <see cref="ReadingLimits.NestedReferences"/> levels of references, then kept without members; a reference to the
    /// schema being expanded is kept without members at once (a schema that contains itself). So what a reference expands to
    /// depends on the reference and the levels left alone, not on the path that led to it: it is expanded once per level,
    /// however many places name it, and a model whose schemas all name each other costs as many steps as it has references.
    /// </summary>
    private Mapping? Map(IOpenApiSchema? schema, ExampleValue? declaredExample, int levels, int left, string? current)
    {
        if (schema is null)
        {
            return null;
        }

        Spend();
        var reference = (schema as OpenApiSchemaReference)?.Reference?.Id;
        if (reference is null)
        {
            return levels >= ReadingLimits.SchemaDepth ? Shallow(schema) : Expanded(schema, declaredExample, levels, left, current);
        }

        if (reference == current || left == 0)
        {
            return Shallow(schema);
        }

        if (declaredExample is not null)
        {
            return Expanded(schema, declaredExample, 0, left - 1, reference);
        }

        if (!remembered.TryGetValue((reference, left), out var mapping))
        {
            mapping = Expanded(schema, null, 0, left - 1, reference);
            remembered[(reference, left)] = mapping;
        }

        return mapping;
    }

    /// <summary>Charges one schema to the budget of the document: a document of references that fan out is refused.</summary>
    private void Spend()
    {
        if (++mapped > ReadingLimits.MappedSchemas)
        {
            throw new TooLargeException();
        }
    }

    /// <summary>A schema without its members: where it contains itself, or lies deeper than the reader goes.</summary>
    private Mapping Shallow(IOpenApiSchema schema)
    {
        var facets = new Facets(schema, Spend);
        return new Mapping(new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(facets.SchemaType(), SchemaMembers.None())), 1);
    }

    private Mapping Expanded(IOpenApiSchema schema, ExampleValue? declaredExample, int levels, int left, string? current)
    {
        var facets = new Facets(schema, Spend);
        var size = 1L;
        var properties = new List<KeyValuePair<string, SchemaSpecification>>();
        foreach (var property in facets.Properties())
        {
            if (Map(property.Value, null, levels + 1, left, current) is { } mapping)
            {
                properties.Add(new(property.Key, mapping.Spec));
                size += mapping.Size;
            }
        }

        var items = Map(facets.Items(), null, levels + 1, left, current);
        size += items?.Size ?? 0;
        if (size > ReadingLimits.UnrolledSchemaNodes)
        {
            throw new TooLargeException();
        }

        var members = new SchemaMembers(new Properties(properties, facets.Required()), items?.Spec);
        return new Mapping(
            new SchemaSpecification(
                new DeclaredValues(declaredExample ?? facets.Example(), new EnumeratedValues(facets.Enumeration())),
                new SchemaStructure(facets.SchemaType(), members),
                facets.Constraints()),
            size);
    }

    private sealed record Mapping(SchemaSpecification Spec, long Size);

    private static ExampleValue? Json(JsonNode? value) => value is null ? null : JsonValue(value);

    /// <summary>The value as compact JSON text; a <c>null</c> value is the text <c>null</c>.</summary>
    private static ExampleValue JsonValue(JsonNode? value)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, Compact))
        {
            if (value is null || JsonNullSentinel.IsJsonNullSentinel(value))
            {
                writer.WriteNullValue();
            }
            else
            {
                value.WriteTo(writer);
            }
        }

        return new ExampleValue(Encoding.UTF8.GetString(stream.ToArray()));
    }

    /// <summary>
    /// What a schema says once its <c>allOf</c> is merged into it: each scalar facet is the schema's own, else the first
    /// member's that says it; its properties are the members' then its own; its required names are all of them.
    /// </summary>
    private sealed class Facets
    {
        private readonly List<IOpenApiSchema> ownFirst = [];
        private readonly List<IOpenApiSchema> membersFirst = [];

        private readonly HashSet<string> collected = [];
        private readonly Action spend;

        internal Facets(IOpenApiSchema schema, Action spend)
        {
            this.spend = spend;
            Collect(schema, 0);
        }

        /// <summary>Each member is collected once however often and however deep it is named (a member that contains itself adds nothing); every one is charged to the document's budget.</summary>
        private void Collect(IOpenApiSchema schema, int levels)
        {
            spend();
            if (schema is OpenApiSchemaReference { Reference.Id: { } id } && !collected.Add(id))
            {
                return;
            }

            // A reference answers every facet by walking its chain: read the schema it names, once.
            var effective = (schema as OpenApiSchemaReference)?.RecursiveTarget ?? schema;
            ownFirst.Add(effective);
            if (levels < ReadingLimits.SchemaDepth)
            {
                foreach (var member in effective.AllOf ?? [])
                {
                    Collect(member, levels + 1);
                }
            }

            membersFirst.Add(effective);
        }

        private T? First<T>(Func<IOpenApiSchema, T?> facet)
            where T : class => ownFirst.Select(facet).FirstOrDefault(value => value is not null);

        private T? FirstValue<T>(Func<IOpenApiSchema, T?> facet)
            where T : struct => ownFirst.Select(facet).FirstOrDefault(value => value is not null);

        internal SchemaType SchemaType()
        {
            var type = ownFirst.Select(schema => schema.Type).Where(declared => declared is not null).Aggregate((JsonSchemaType)0, (all, declared) => all | declared!.Value);
            var name = TypeNames.FirstOrDefault(known => type.HasFlag(known.Type)).Name;
            return new SchemaType(new DeclaredType(name!, type.HasFlag(JsonSchemaType.Null)), First(schema => schema.Format));
        }

        internal OrderedDictionary<string, IOpenApiSchema> Properties()
        {
            var merged = new OrderedDictionary<string, IOpenApiSchema>();
            foreach (var property in membersFirst.SelectMany(schema => schema.Properties ?? new Dictionary<string, IOpenApiSchema>()))
            {
                merged[property.Key] = property.Value;
            }

            return merged;
        }

        internal IReadOnlyList<string> Required() =>
            [.. ownFirst.SelectMany(schema => (IEnumerable<string>?)schema.Required ?? []).Distinct()];

        internal IOpenApiSchema? Items() => First(schema => schema.Items);

        internal IReadOnlyList<ExampleValue> Enumeration() =>
            [.. (First(schema => schema.Enum is { Count: > 0 } values ? values : null) ?? []).Select(JsonValue)];

#pragma warning disable CS0618 // Example is deprecated in 3.1 for Examples: both are declared examples.
        internal ExampleValue? Example() =>
            Json(First(schema => schema.Example)) ?? Json(First(schema => schema.Examples is { Count: > 0 } examples ? examples[0] : null));
#pragma warning restore CS0618

        internal SchemaConstraints Constraints() =>
            new(
                new NumericRange(
                    Bound(First(schema => schema.Minimum), First(schema => schema.ExclusiveMinimum)),
                    Bound(First(schema => schema.Maximum), First(schema => schema.ExclusiveMaximum)),
                    FirstValue(schema => schema.MultipleOf) is { } step ? new BigDecimal(step.ToString(System.Globalization.CultureInfo.InvariantCulture)) : null),
                new LengthRange(FirstValue(schema => schema.MinLength), FirstValue(schema => schema.MaxLength)),
                First(schema => schema.Pattern));

        /// <summary>The exclusive value wins (the library reads 3.0's boolean flag as one too); else the inclusive bound.</summary>
        private static NumericBound? Bound(string? value, string? exclusiveValue) =>
            Number(exclusiveValue) is { } stricter ? new NumericBound(stricter, true)
            : Number(value) is { } bound ? new NumericBound(bound, false)
            : null;

        private static BigDecimal? Number(string? text)
        {
            try
            {
                return text is null ? null : new BigDecimal(text);
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }

    internal sealed class TooLargeException : Exception
    {
    }
}
