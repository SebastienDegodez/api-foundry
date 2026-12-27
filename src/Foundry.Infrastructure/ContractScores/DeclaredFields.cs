using Foundry.Domain.ContractScores;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// The fields and the parameters of an OpenAPI contract, each read where it is declared: a schema, a parameter, a request body
/// or a response of the components counts once however many operations refer to it, so that the walk follows no reference.
/// The description of a field is its own, else that of the schema it refers to.
/// </summary>
internal sealed class DeclaredFields
{
    private const int ItemsDepth = 8;

    private readonly List<ContractField> found = [];

    private DeclaredFields()
    {
    }

    internal static IReadOnlyList<ContractField> Of(OpenApiDocument api)
    {
        var fields = new DeclaredFields();
        fields.Components(api.Components);
        foreach (var item in api.Paths.Values)
        {
            fields.Parameters(item.Parameters);
            fields.Operations(item.Operations?.Values);
        }

        return fields.found;
    }

    private void Components(OpenApiComponents? components)
    {
        Parameters(components?.Parameters?.Values);
        Schemas(components?.Schemas?.Values);
        foreach (var body in components?.RequestBodies?.Values ?? [])
        {
            Contents(MediaTypes.Of(body));
        }

        foreach (var response in components?.Responses?.Values ?? [])
        {
            Contents(MediaTypes.Of(response));
        }
    }

    private void Operations(IEnumerable<OpenApiOperation>? operations)
    {
        foreach (var operation in operations ?? [])
        {
            Parameters(operation.Parameters);
            Contents(operation.RequestBody is OpenApiRequestBodyReference ? [] : MediaTypes.Of(operation.RequestBody));
            Contents(MediaTypes.OfResponses(operation, response => response is not OpenApiResponseReference));
        }
    }

    private void Parameters(IEnumerable<IOpenApiParameter>? parameters)
    {
        foreach (var parameter in (parameters ?? []).Where(parameter => parameter is not OpenApiParameterReference))
        {
            var schema = parameter.Schema ?? parameter.Content?.Values.FirstOrDefault()?.Schema;
            Add(parameter.Description, schema);
            Schema(schema);
        }
    }

    private void Contents(IEnumerable<KeyValuePair<string, IOpenApiMediaType>> contents) => Schemas(contents.Select(content => content.Value.Schema));

    private void Schemas(IEnumerable<IOpenApiSchema?>? schemas)
    {
        foreach (var schema in schemas ?? [])
        {
            Schema(schema);
        }
    }

    /// <summary>The fields a schema declares itself, at every depth; those of a schema it refers to are read where that one is declared.</summary>
    private void Schema(IOpenApiSchema? schema)
    {
        if (schema is null or OpenApiSchemaReference)
        {
            return;
        }

        foreach (var property in schema.Properties?.Values ?? [])
        {
            Add(property.Description, property);
        }

        Schemas(schema.Properties?.Values);
        Schemas([schema.Items, schema.AdditionalProperties, .. schema.AllOf ?? [], .. schema.AnyOf ?? [], .. schema.OneOf ?? []]);
    }

    private void Add(string? description, IOpenApiSchema? schema) =>
        found.Add(new ContractField(!string.IsNullOrWhiteSpace(description), Read(schema, ItemsDepth)));

    /// <summary>The schema of a field, that of the items of a list down to a depth no real contract reaches: a list of itself has no end.</summary>
    private static FieldSchema Read(IOpenApiSchema? schema, int depth) => new(
        new SchemaKeywords(TypeOf(schema?.Type), Keywords(schema).ToHashSet()),
        schema?.Items is { } items && depth > 0 ? Read(items, depth - 1) : null);

    /// <summary>Its one type, <c>null</c> aside; none for a schema that gives none, or several.</summary>
    private static string? TypeOf(JsonSchemaType? type) => (type & ~JsonSchemaType.Null) switch
    {
        JsonSchemaType.String => "string",
        JsonSchemaType.Integer => "integer",
        JsonSchemaType.Number => "number",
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
            ("additionalProperties", schema?.AdditionalProperties is { } added && (added.Type is not null || added.Properties?.Count > 0 || added.AllOf?.Count > 0 || added.AnyOf?.Count > 0 || added.OneOf?.Count > 0)),
        ];
        return keywords.Where(keyword => keyword.Written).Select(keyword => keyword.Name);
    }
}
