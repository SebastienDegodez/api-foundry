using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.Yaml;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ExampleCorrection;

/// <summary>
/// The text a request sends in a header, from the value a person typed (#965): the elements of a list separated by commas, as
/// Microcks reads them (<c>["a","c"]</c> is <c>a,c</c>), a JSON string without its quotes, anything else as it was typed.
/// </summary>
internal static class SentHeader
{
    private const string Place = "headers";

    /// <summary>Whether a path is the one of a header (<c>request.headers.X-Channel</c>).</summary>
    internal static bool IsAt(string path) => ExampleSegment.Of(path) is [_, { Name: Place }, _];

    internal static string Of(string typed) => Parsed(typed) switch
    {
        JsonArray elements => string.Join(',', elements.Select(Text)),
        JsonValue value when value.GetValueKind() == JsonValueKind.String => Text(value),
        _ => typed,
    };

    /// <summary>The value its schema judges: the elements of a list read back from the text, a text that stays a text.</summary>
    internal static JsonNode? Judged(string typed, IOpenApiSchema schema) => schema switch
    {
        { Type: { } type } when type.HasFlag(JsonSchemaType.Array) => new JsonArray([.. Of(typed).Split(',').Select(element => Scalar(element, schema.Items))]),
        _ => Scalar(Of(typed), schema),
    };

    private static JsonNode? Scalar(string text, IOpenApiSchema? schema) =>
        schema?.Type is { } type && type.HasFlag(JsonSchemaType.String) ? JsonValue.Create(text) : Parsed(text) ?? JsonValue.Create(text);

    private static string Text(JsonNode? node) =>
        node is null ? "null" : node.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : node.ToJsonString();

    /// <summary>The JSON of a text; none when it is not wholly JSON.</summary>
    private static JsonNode? Parsed(string text)
    {
        try
        {
            return JsonNode.Parse(text, documentOptions: JsonAsYaml.Reading);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
