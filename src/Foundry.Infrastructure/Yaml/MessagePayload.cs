using System.Text.Json;
using System.Text.Json.Nodes;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Yaml;

/// <summary>
/// The content of a message in an APIExamples file: an object or a list as it is; anything else as the text of its JSON
/// (<c>"42"</c>), the only form the schema of the file admits, which Microcks sends as that JSON.
/// </summary>
internal static class MessagePayload
{
    /// <summary>Where the content of a message sits in its example.</summary>
    internal const string Place = "eventMessage.payload";

    /// <summary>The node of a content a person typed: its JSON, a text that is not wholly JSON as the JSON string it is.</summary>
    internal static YamlNode Written(string typed) =>
        JsonAsYaml.Parsed(typed) is not { } parsed ? JsonAsYaml.Text(JsonValue.Create(typed).ToJsonString())
        : parsed is YamlScalarNode ? JsonAsYaml.Text(typed.Trim())
        : parsed;

    /// <summary>The value the file means: that of the JSON a text writes.</summary>
    internal static JsonNode? Read(JsonNode? written)
    {
        if (written is not JsonValue value || !value.TryGetValue<string>(out var text))
        {
            return written;
        }

        try
        {
            return JsonNode.Parse(text, documentOptions: JsonAsYaml.Reading);
        }
        catch (JsonException)
        {
            return written;
        }
    }
}
