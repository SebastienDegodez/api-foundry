using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// Translates the parameters, request bodies, responses and schemas the reader holds into the design's value objects; every
/// example value becomes JSON text. Port of the Java <c>OpenApiSchemas</c>.
/// </summary>
internal static class OpenApiSchemas
{
    private const string DeclaredExample = "example";
    private const string Path = "path";
    private const string Query = "query";

    public static RequestSpecification Request(IEnumerable<SwParameter> pathParameters, IEnumerable<SwParameter> operationParameters, SwBody? body) =>
        new(Parameters(pathParameters, operationParameters), RequestBody(body));

    /// <summary>
    /// The path and query parameters an example gives values to, by name, as Microcks reads them: an operation's parameter
    /// replaces its path item's of the same name and place, a header or a cookie is no example parameter, and a query
    /// parameter named as a path parameter gives way to it.
    /// </summary>
    private static ParameterSpecifications Parameters(IEnumerable<SwParameter> pathParameters, IEnumerable<SwParameter> operationParameters)
    {
        var byPlace = new OrderedDictionary<string, SwParameter>(StringComparer.Ordinal);
        foreach (var parameter in pathParameters.Concat(operationParameters).Where(parameter => parameter.Name is not null && Place(parameter) is Path or Query))
        {
            byPlace[Place(parameter) + " " + parameter.Name] = parameter;
        }

        var parameters = new OrderedDictionary<string, SchemaSpecification>(StringComparer.Ordinal);
        foreach (var place in new[] { Path, Query })
        {
            foreach (var parameter in byPlace.Values.Where(parameter => Place(parameter) == place && !parameters.ContainsKey(parameter.Name!)))
            {
                if (Schema(parameter.Schema, DeclaredFirst(parameter.Example, parameter.Examples)) is { } schema)
                {
                    parameters[parameter.Name!] = schema;
                }
            }
        }

        return new ParameterSpecifications(parameters);
    }

    private static string Place(SwParameter parameter) => parameter.In ?? Query;

    private static SchemaSpecification? RequestBody(SwBody? body) =>
        body?.Content is { Count: > 0 } content && content.Values.First() is var media
            ? Schema(media.Schema, DeclaredFirst(media.Example, media.Examples))
            : null;

    /// <summary>The responses an operation declares, in contract order, and the names of the headers each status declares (E2.9).</summary>
    public static ResponseSpecifications Responses(OrderedDictionary<string, SwResponse>? declared)
    {
        var headers = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var responses = new List<ResponseSpecification>();
        foreach (var response in declared ?? [])
        {
            headers[response.Key] = response.Value.Headers;
            responses.Add(Response(response.Key, response.Value));
        }

        return new ResponseSpecifications(responses, new DeclaredHeaders(headers));
    }

    private static ResponseSpecification Response(string status, SwResponse response) =>
        new(
            status,
            response.Content is { Count: > 0 } content ? Content(content.First()) : null,
            (response.Content?.Keys ?? Enumerable.Empty<string>()).Select(type => new MediaType(type)).ToValueList());

    private static DeclaredContent Content(KeyValuePair<string, SwMedia> media) =>
        new(new MediaType(media.Key), new BodySpecification(Schema(media.Value.Schema, null), ExamplesOf(media.Value)));

    private static DeclaredExamples ExamplesOf(SwMedia media)
    {
        var examples = new OrderedDictionary<string, ExampleValue>(StringComparer.Ordinal);
        if (media.Example is { } example)
        {
            examples[DeclaredExample] = new ExampleValue(example.Json);
        }

        foreach (var named in media.Examples ?? [])
        {
            examples[named.Key] = new ExampleValue(named.Value.Value?.Json ?? "null");
        }

        return new DeclaredExamples(examples);
    }

    /// <summary>The example when there is one, else the value of the first named example (none when it has none).</summary>
    private static ExampleValue? DeclaredFirst(Ex? example, OrderedDictionary<string, SwExample>? named) =>
        example is not null
            ? new ExampleValue(example.Json)
            : named is { Count: > 0 } && named.Values.First().Value is { } value ? new ExampleValue(value.Json) : null;

    private static SchemaSpecification? Schema(Sw? schema, ExampleValue? declaredExample) =>
        schema is null
            ? null
            : Spent() ?? new SchemaSpecification(
                ValuesOf(schema, declaredExample),
                new SchemaStructure(new SchemaType(TypeOf(schema), schema.Format), Members(schema)),
                Constraints(schema));

    private static SchemaSpecification? Spent()
    {
        ReadingLimits.Spend();
        return null;
    }

    /// <summary>Its type, and whether it admits <c>null</c>: <c>nullable: true</c> (OpenAPI 3.0) or <c>"null"</c> among its types (3.1), whose other type names it.</summary>
    private static DeclaredType TypeOf(Sw schema)
    {
        var types = schema.Types ?? [];
        var name = schema.Type ?? types.FirstOrDefault(type => type != "null");
        return new DeclaredType(name!, schema.Nullable == true || types.Contains("null"));
    }

    /// <summary>Minimum, maximum (OpenAPI 3.0 exclusive flags, 3.1 exclusive values), <c>multipleOf</c>, minLength, maxLength and pattern.</summary>
    private static SchemaConstraints Constraints(Sw schema) =>
        new(
            new NumericRange(
                Bound(schema.Minimum, schema.ExclusiveMinimum, schema.ExclusiveMinimumValue),
                Bound(schema.Maximum, schema.ExclusiveMaximum, schema.ExclusiveMaximumValue),
                schema.MultipleOf),
            new LengthRange(schema.MinLength, schema.MaxLength),
            schema.Pattern);

    private static NumericBound? Bound(BigDecimal? value, bool? exclusive, BigDecimal? exclusiveValue) =>
        exclusiveValue is { } bound
            ? new NumericBound(bound, true)
            : value is { } inclusive ? new NumericBound(inclusive, exclusive == true) : null;

    private static DeclaredValues ValuesOf(Sw schema, ExampleValue? declaredExample) =>
        new(
            declaredExample ?? (schema.Example is { } example ? new ExampleValue(example.Json) : null),
            new EnumeratedValues((schema.Enum ?? []).Select(value => new ExampleValue(value))));

    private static SchemaMembers Members(Sw schema)
    {
        var properties = new OrderedDictionary<string, SchemaSpecification>(StringComparer.Ordinal);
        foreach (var property in schema.Properties ?? [])
        {
            if (Schema(property.Value, null) is { } spec)
            {
                properties[property.Key] = spec;
            }
        }

        return new SchemaMembers(new Properties(properties, schema.Required ?? []), Schema(schema.Items, null));
    }
}
