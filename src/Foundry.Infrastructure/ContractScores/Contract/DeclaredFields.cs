using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// The fields and the parameters of an OpenAPI contract, each read where it is declared: a schema, a parameter, a request body
/// or a response of the components counts once however many operations refer to it, so that the walk follows no reference.
/// The description of a field is its own, else that of the schema it refers to.
/// </summary>
internal sealed class DeclaredFields
{
    private const int ItemsDepth = 8;

    private readonly List<ContractField> found = [];
    private readonly List<ContractPlace> hiddenContents = [];

    private DeclaredFields()
    {
    }

    internal static ContractFields Of(OpenApiDocument api)
    {
        var fields = new DeclaredFields();
        fields.Components(api.Components);
        foreach (var (path, item) in api.Paths.Where(path => path.Value is not null).DistinctBy(path => Declared(path.Value)))
        {
            fields.Parameters(path, item.Parameters);
            fields.Operations(path, item);
        }

        return new ContractFields(fields.found, fields.hiddenContents);
    }

    /// <summary>Where a path is declared: itself, or the path item of the components it refers to.</summary>
    private static object Declared(IOpenApiPathItem item) => (item as OpenApiPathItemReference)?.Target ?? item;

    private void Components(OpenApiComponents? components)
    {
        foreach (var (name, parameter) in components?.Parameters ?? new Dictionary<string, IOpenApiParameter>())
        {
            Parameters(name, [parameter]);
        }

        foreach (var (name, schema) in components?.Schemas ?? new Dictionary<string, IOpenApiSchema>())
        {
            Schema(name, schema);
        }

        foreach (var (name, body) in components?.RequestBodies?.Where(body => body.Value is not OpenApiRequestBodyReference) ?? [])
        {
            Contents(new ContractPlace(name), MediaTypes.Of(body));
        }

        foreach (var (name, response) in components?.Responses?.Where(response => response.Value is not (null or OpenApiResponseReference)) ?? [])
        {
            Contents(new ContractPlace(name), MediaTypes.Of(response));
        }
    }

    private void Operations(string path, IOpenApiPathItem item)
    {
        foreach (var (method, operation) in item.Operations ?? [])
        {
            var name = new PathOperation(path, item, method.Method, operation).Name;
            Parameters(name, operation.Parameters);
            Contents(new ContractPlace(name, MediaTypes.RequestBody), operation.RequestBody is OpenApiRequestBodyReference ? [] : MediaTypes.Of(operation.RequestBody));
            foreach (var (status, response) in MediaTypes.ResponsesOf(operation).Where(response => response.Value is not OpenApiResponseReference))
            {
                Contents(new ContractPlace(name, status), MediaTypes.Of(response));
            }
        }
    }

    private void Parameters(string owner, IEnumerable<IOpenApiParameter>? parameters)
    {
        foreach (var parameter in (parameters ?? []).Where(parameter => parameter is not (null or OpenApiParameterReference)))
        {
            var schema = parameter.Schema ?? parameter.Content?.Values.FirstOrDefault()?.Schema;
            Add(new FieldName(NameOf(parameter), new ContractPlace(owner, parameter.Name)), string.IsNullOrWhiteSpace(parameter.Description) ? schema?.Description : parameter.Description, schema);
            Schema(owner, schema);
        }
    }

    /// <summary>The fields of these contents. One that is not JSON (a file, a form) has no field to hide: without a schema that says something, it is not counted.</summary>
    private void Contents(ContractPlace place, IEnumerable<KeyValuePair<string, IOpenApiMediaType>> contents)
    {
        foreach (var (name, content) in contents)
        {
            if (SaysNothing(content.Schema) && new MediaType(name).IsJson())
            {
                hiddenContents.Add(place);
            }

            Schema(place.Owner, content.Schema);
        }
    }

    private void Schemas(string owner, IEnumerable<IOpenApiSchema?>? schemas)
    {
        foreach (var schema in schemas ?? [])
        {
            Schema(owner, schema);
        }
    }

    /// <summary>The fields a schema declares itself, at every depth, each placed by its name in the shared schema or the operation that holds them all; those of a schema it refers to are read where that one is declared.</summary>
    private void Schema(string owner, IOpenApiSchema? schema)
    {
        if (schema is null or OpenApiSchemaReference)
        {
            return;
        }

        foreach (var (name, property) in schema.Properties ?? new Dictionary<string, IOpenApiSchema>())
        {
            Add(new FieldName(name, new ContractPlace(owner, name)), property?.Description, property);
        }

        Schemas(owner, schema.Properties?.Values);
        Schemas(owner, schema.PatternProperties?.Values);
        Schemas(owner, schema.Definitions?.Values);
        Schemas(owner, [schema.Items, schema.AdditionalProperties, .. schema.AllOf ?? [], .. schema.AnyOf ?? [], .. schema.OneOf ?? []]);
    }

    /// <summary>The name of a parameter; none for a header or a cookie, whose names follow HTTP and not the contract.</summary>
    private static string NameOf(IOpenApiParameter parameter) => parameter.In is ParameterLocation.Header or ParameterLocation.Cookie ? string.Empty : parameter.Name ?? string.Empty;

    private void Add(FieldName name, string? description, IOpenApiSchema? schema) =>
        found.Add(new ContractField(new FieldWording(name, !string.IsNullOrWhiteSpace(description)), Read(schema, ItemsDepth)));

    /// <summary>The schema of a field, that of the items of a list down to a depth no real contract reaches: a list of itself has no end.</summary>
    private static FieldSchema Read(IOpenApiSchema? schema, int depth) => new(
        new SchemaKeywords(new SchemaType(TypeOf(schema?.Type), schema?.Format), Keywords(schema).ToHashSet()),
        schema?.Items is { } items && depth > 0 ? Read(items, depth - 1) : null);

    /// <summary>Whether a schema tells nothing of what it describes: none, an empty one, as the generators write it, or a reference to nothing.</summary>
    internal static bool SaysNothing(IOpenApiSchema? schema) => schema is null or OpenApiSchemaReference { Target: null }
        || (schema.Type is null && schema.Items is null && !Keywords(schema).Any());

    /// <summary>Its one type, <c>null</c> aside; none for a schema that gives none, or several.</summary>
    private static string? TypeOf(JsonSchemaType? type) => (type & ~JsonSchemaType.Null) switch
    {
        JsonSchemaType.String => "string",
        JsonSchemaType.Integer => "integer",
        JsonSchemaType.Number or (JsonSchemaType.Integer | JsonSchemaType.Number) => "number",
        JsonSchemaType.Boolean => "boolean",
        JsonSchemaType.Array => "array",
        JsonSchemaType.Object => "object",
        _ => null,
    };

    /// <summary>The keywords that may tell the permitted values; <c>additionalProperties</c> only when it says what it takes.</summary>
    private static IEnumerable<string> Keywords(IOpenApiSchema? schema)
    {
        (string Name, bool Written)[] keywords =
        [
            ("enum", schema?.Enum?.Count > 0),
            ("const", schema?.Const is not null),
            ("allOf", schema?.AllOf?.Count > 0),
            ("anyOf", schema?.AnyOf?.Count > 0),
            ("oneOf", schema?.OneOf?.Count > 0),
            ("format", !string.IsNullOrWhiteSpace(schema?.Format)),
            ("pattern", !string.IsNullOrWhiteSpace(schema?.Pattern)),
            ("maxLength", schema?.MaxLength is not null),
            ("properties", schema?.Properties?.Count > 0),
            ("patternProperties", schema?.PatternProperties?.Count > 0),
            ("additionalProperties", schema?.AdditionalProperties is { } added && (added.Type is not null || Keywords(added).Any())),
        ];
        return keywords.Where(keyword => keyword.Written).Select(keyword => keyword.Name);
    }
}
