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
internal sealed class OpenApiSchemas(IReadOnlySet<string> credentialHeaders)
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

    /// <summary>The headers a parameter never describes: OpenAPI ignores its definition.</summary>
    private static readonly HashSet<string> IgnoredHeaders = new(["Accept", "Content-Type", "Authorization"], StringComparer.OrdinalIgnoreCase);

    private static readonly JsonWriterOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly Dictionary<(string Reference, int Left), Mapping> remembered = [];
    private readonly Dictionary<string, int> components = [];
    private readonly Dictionary<string, OpenApiSchemaReference> known = [];
    private int nextComponent;
    private int mapped;

    /// <summary>The request of an operation: its parameters, what a request must send, the credential included (#626), and its body.</summary>
    internal RequestSpecification Request(
        IList<IOpenApiParameter>? pathParameters, IList<IOpenApiParameter>? operationParameters, IOpenApiRequestBody? body, RequiredCredential? credential) =>
        new(Parameters(pathParameters, operationParameters, credential), RequestBody(body));

    /// <summary>
    /// The path and query parameters an example gives values to, by name, as Microcks reads them: an operation's parameter
    /// replaces its path item's of the same name and place, a cookie is no example parameter, a header is
    /// kept apart (<see cref="Headers"/>), and a query parameter named as a path parameter gives way to it; with the values the named examples of the path parameters take,
    /// and what a request must send: the parameters marked required and the credential (#626).
    /// </summary>
    private ParameterSpecifications Parameters(IList<IOpenApiParameter>? pathParameters, IList<IOpenApiParameter>? operationParameters, RequiredCredential? credential)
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

        var required = byPlace.Values.Where(parameter => parameter.Required).Select(parameter => parameter.Name!);
        return new ParameterSpecifications(
            parameters, Served(byPlace.Values.Where(parameter => Place(parameter) == Path)), new RequestRequirements([.. required.Distinct()], credential)
            {
                Headers = Headers((pathParameters ?? []).Concat(operationParameters ?? [])),
            });
    }

    /// <summary>
    /// The headers a request declares (#965), by name whatever its case, an operation's replacing its path item's; without those
    /// OpenAPI ignores as parameters nor those that carry a credential, which the security schemes describe. One without a
    /// schema (<c>content</c>) is kept untyped, so that a required one is noted rather than forgotten.
    /// </summary>
    private HeaderSpecifications Headers(IEnumerable<IOpenApiParameter> declared)
    {
        var byName = new OrderedDictionary<string, IOpenApiParameter>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in declared.Where(parameter =>
            parameter is { In: ParameterLocation.Header, Name: { } name } && !IgnoredHeaders.Contains(name) && !credentialHeaders.Contains(name)))
        {
            byName[header.Name!] = header;
        }

        return new HeaderSpecifications(
            new OrderedDictionary<string, SchemaSpecification>(byName.Values.Select(header => KeyValuePair.Create(
                header.Name!, Schema(header.Schema ?? new OpenApiSchema(), DeclaredOf(header.Example, header.Examples), 0)!))),
            byName.Values.Where(header => header.Required).Select(header => header.Name!));
    }

    /// <summary>
    /// The values the named examples of the path parameters give them, by name: Microcks serves the contract's own example of
    /// each name on that value (PRD §5).
    /// </summary>
    private static Dictionary<string, IReadOnlyList<ExampleValue>> Served(IEnumerable<IOpenApiParameter> pathParameters) =>
        pathParameters
            .Where(parameter => parameter.Examples is { Count: > 0 })
            .ToDictionary(
                parameter => parameter.Name!,
                parameter => (IReadOnlyList<ExampleValue>)[.. parameter.Examples!.Values.Select(example => JsonValue(example.Value)).Distinct()]);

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
        // An empty status stands for no answer at all (a message): a REST contract that writes one declares nothing.
        var declared = (responses ?? []).Where(response => response.Key.Length > 0).ToList();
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

    private DeclaredContent Content(KeyValuePair<string, IOpenApiMediaType> media) =>
        new(new MediaType(media.Key), new BodySpecification(Schema(media.Value.Schema, null, 0), DeclaredExamples(media.Value)));

    private static DeclaredExamples DeclaredExamples(IOpenApiMediaType media)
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
        Map(schema, declaredExample, levels, ReadingLimits.NestedReferences, null, 0)?.Spec;

    /// <summary>
    /// A schema, as the design sees it, and how many nodes it unrolls to. The references of a document form a graph, and
    /// a reference is followed according to where it leads: to a schema outside the cycle the expanding one belongs to
    /// (an edge that is on no cycle) it is always followed in full, and what it expands to is remembered, since it does not
    /// depend on the path that led there; within a cycle (Order, Customer, Order…) it is followed through at most
    /// <see cref="ReadingLimits.NestedReferences"/> levels, then kept without members, and a reference to the schema being
    /// expanded is kept without members at once. What a reference expands to depends on the reference and the cyclic levels
    /// left alone, so it is expanded once per level however many places name it: a model whose schemas all name each other
    /// costs as many steps as it has references. Hostile fan-out is bounded by the unrolled size of one schema and the
    /// document's budget; a chain of references nested more than <see cref="ReadingLimits.ReferenceDepth"/> deep is refused.
    /// </summary>
    private Mapping? Map(IOpenApiSchema? schema, ExampleValue? declaredExample, int levels, int left, string? current, int depth)
    {
        if (schema is null)
        {
            return null;
        }

        Spend();
        if (schema is not OpenApiSchemaReference { Reference.Id: { } reference } named)
        {
            return levels >= ReadingLimits.SchemaDepth ? Shallow(schema) : Expanded(schema, declaredExample, levels, left, current, depth);
        }

        var component = ComponentOf(named);
        var cyclic = current is not null && components[current] == component;
        if (reference == current || (cyclic && left == 0))
        {
            return Shallow(schema);
        }

        if (depth >= ReadingLimits.ReferenceDepth)
        {
            throw new TooLargeException();
        }

        var entering = cyclic ? left : ReadingLimits.NestedReferences;
        if (declaredExample is not null)
        {
            return Expanded(schema, declaredExample, 0, entering - 1, reference, depth + 1);
        }

        if (!remembered.TryGetValue((reference, entering), out var mapping))
        {
            mapping = Expanded(schema, null, 0, entering - 1, reference, depth + 1);
            remembered[(reference, entering)] = mapping;
        }

        return mapping;
    }

    /// <summary>The cycle a reference belongs to, found once for the references it leads to (Tarjan's algorithm, no recursion).</summary>
    private int ComponentOf(OpenApiSchemaReference reference)
    {
        var id = reference.Reference.Id!;
        known.TryAdd(id, reference);
        if (!components.ContainsKey(id))
        {
            FindComponents(id);
        }

        return components[id];
    }

    private void FindComponents(string start)
    {
        var order = new Dictionary<string, int>();
        var low = new Dictionary<string, int>();
        var open = new Stack<string>();
        var onOpen = new HashSet<string>();
        var work = new Stack<(string Id, List<string> Next, int[] Position)>();

        void Enter(string id)
        {
            order[id] = low[id] = order.Count;
            open.Push(id);
            onOpen.Add(id);
            work.Push((id, Leads(known[id]), [0]));
        }

        Enter(start);
        while (work.Count > 0)
        {
            var (id, next, position) = work.Peek();
            if (position[0] < next.Count)
            {
                var successor = next[position[0]++];
                if (components.ContainsKey(successor))
                {
                    continue;
                }

                if (!order.TryGetValue(successor, out var seen))
                {
                    Enter(successor);
                }
                else if (onOpen.Contains(successor))
                {
                    low[id] = Math.Min(low[id], seen);
                }

                continue;
            }

            work.Pop();
            if (work.Count > 0)
            {
                var parent = work.Peek().Id;
                low[parent] = Math.Min(low[parent], low[id]);
            }

            if (low[id] == order[id])
            {
                var component = nextComponent++;
                string member;
                do
                {
                    member = open.Pop();
                    onOpen.Remove(member);
                    components[member] = component;
                }
                while (member != id);
            }
        }
    }

    /// <summary>The references a reference's schema names directly: in its properties, items and <c>allOf</c> members, inline schemas read through.</summary>
    private List<string> Leads(OpenApiSchemaReference reference)
    {
        var ids = new List<string>();
        Collect(reference.RecursiveTarget, ids, 0);
        return ids;
    }

    private void Collect(IOpenApiSchema? schema, List<string> ids, int levels)
    {
        if (schema is null || levels > ReadingLimits.Depth)
        {
            return;
        }

        foreach (var part in (schema.AllOf ?? []).Concat(schema.Properties?.Values ?? []).Append(schema.Items))
        {
            if (part is OpenApiSchemaReference { Reference.Id: { } id } named)
            {
                known.TryAdd(id, named);
                ids.Add(id);
            }
            else
            {
                Collect(part, ids, levels + 1);
            }
        }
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

    private Mapping Expanded(IOpenApiSchema schema, ExampleValue? declaredExample, int levels, int left, string? current, int depth)
    {
        var facets = new Facets(schema, Spend);
        var size = 1L;
        var properties = new List<KeyValuePair<string, SchemaSpecification>>();
        foreach (var property in facets.Properties())
        {
            if (Map(property.Value, null, levels + 1, left, current, depth) is { } mapping)
            {
                properties.Add(new(property.Key, mapping.Spec));
                size += mapping.Size;
            }
        }

        var items = Map(facets.Items(), null, levels + 1, left, current, depth);
        size += items?.Size ?? 0;
        if (size > ReadingLimits.UnrolledSchemaNodes)
        {
            throw new TooLargeException();
        }

        var members = new SchemaMembers(new Properties(properties, facets.Required(), facets.Additional()), items?.Spec);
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
            if (WrittenNulls.In(value) is not { } written)
            {
                writer.WriteNullValue();
            }
            else
            {
                written.WriteTo(writer);
            }
        }

        return new ExampleValue(Encoding.UTF8.GetString(stream.ToArray()));
    }

    /// <summary>
    /// What a schema says once its <c>allOf</c> is merged into it: each scalar facet (<c>additionalProperties</c> among
    /// them) is the schema's own, else the first member's that says it; its properties are the members' then its own; its required names are all of them.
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

        /// <summary>
        /// What it says of the members it does not declare: <c>false</c> forbids them, a schema admits them (the guard
        /// spells <c>true</c> as the empty schema, see <see cref="OpenObjects"/>), the library reads nothing else.
        /// </summary>
        internal AdditionalProperties Additional() =>
            ownFirst.Select(Admission).FirstOrDefault(said => said is not null) ?? AdditionalProperties.Unspecified();

        private static AdditionalProperties? Admission(IOpenApiSchema schema) =>
            !schema.AdditionalPropertiesAllowed ? AdditionalProperties.Forbidden()
            : schema.AdditionalProperties is not null ? AdditionalProperties.Admitted()
            : null;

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
                    FirstValue(schema => schema.MultipleOf)),
                new LengthRange(FirstValue(schema => schema.MinLength), FirstValue(schema => schema.MaxLength)),
                First(schema => schema.Pattern));

        /// <summary>The exclusive value wins (the library reads 3.0's boolean flag as one too); else the inclusive bound.</summary>
        private static NumericBound? Bound(string? value, string? exclusiveValue) =>
            Number(exclusiveValue) is { } stricter ? new NumericBound(stricter, true)
            : Number(value) is { } bound ? new NumericBound(bound, false)
            : null;

        private static decimal? Number(string? text) =>
            text is null ? null : ExactDecimal.Parse(text, System.Globalization.NumberStyles.Float);
    }

    internal sealed class TooLargeException : Exception
    {
    }
}
