using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.GraphQl;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.Yaml;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Reads the examples an APIExamples text delivers for an API (same <c>metadata.name</c> and <c>version</c>): the request
/// each one sends and the status it answers, the values as the JSON the contract reader writes, so that they compare with
/// generated ones. A text that is no readable YAML, another kind or another API delivers nothing.
/// </summary>
internal static class ExamplesInPlaceYaml
{
    private const string Kind = "APIExamples";

    private static readonly JsonWriterOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The examples the text delivers for the API, in its order.</summary>
    internal static IEnumerable<ExampleInPlace> Of(ApiIdentity api, string text) =>
        YamlDocument.Read(text).Tree is JsonObject root && Text(root["kind"]) == Kind && Names(root["metadata"] as JsonObject, api)
            ? Members(root["operations"]).SelectMany(operation => Members(operation.Value)
                .Where(example => example.Value is JsonObject)
                .Select(example => Delivered(new ExampleKey(GraphQlFileKeys.Of(operation.Key, example.Value), new ExampleName(example.Key)), example.Value!)))
            : [];

    private static bool Names(JsonObject? metadata, ApiIdentity api) =>
        metadata is not null && ApiIdentity.Of(Text(metadata["name"]) ?? string.Empty, Text(metadata["version"]) ?? string.Empty) == api;

    private static ExampleInPlace Delivered(ExampleKey key, JsonNode example)
    {
        var request = example["request"] as JsonObject;
        var parameters = Members(request?["parameters"]).ToDictionary(parameter => parameter.Key, parameter => Value(parameter.Value));
        var headers = Members(request?["headers"]).ToDictionary(header => header.Key, header => Text(header.Value) ?? string.Empty);
        return new ExampleInPlace(key, new ExampleExchange(
            new ExampleRequest(new ExampleParameters(parameters, headers), request?["body"] is { } body ? Value(Body(body)) : null),
            new ExampleResponse(Text((example["response"] as JsonObject)?["status"]) ?? string.Empty, null)));
    }

    /// <summary>The body a person wrote as the text of its JSON is that JSON, as Microcks sends it.</summary>
    private static JsonNode Body(JsonNode body) =>
        body.GetValueKind() == JsonValueKind.String && body.GetValue<string>().TrimStart().StartsWith('{') ? Parsed(body.GetValue<string>()) ?? body : body;

    private static JsonNode? Parsed(string json)
    {
        try
        {
            return JsonNode.Parse(json, documentOptions: JsonAsYaml.Reading);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IEnumerable<KeyValuePair<string, JsonNode?>> Members(JsonNode? node) => node as JsonObject ?? [];

    private static string? Text(JsonNode? node) =>
        node is null ? null : node.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : node.ToJsonString();

    private static ExampleValue Value(JsonNode? node)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, Compact))
        {
            if (node is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                node.WriteTo(writer);
            }
        }

        return new ExampleValue(Encoding.UTF8.GetString(stream.ToArray()));
    }
}
