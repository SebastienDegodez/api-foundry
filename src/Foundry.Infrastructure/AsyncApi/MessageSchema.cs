using System.Text.Json.Nodes;

namespace Foundry.Infrastructure.AsyncApi;

/// <summary>The language of a schema: JSON Schema, which AsyncAPI writes by default, Avro, or another one Foundry does not read.</summary>
internal enum SchemaLanguage
{
    Json,
    Avro,
    Other,
}

/// <summary>
/// The schema of the content or of the headers of a message, and its language: the second version of AsyncAPI names it on the
/// message, the third beside the schema (<c>schemaFormat</c>).
/// </summary>
internal sealed record MessageSchema(JsonNode? Node, SchemaLanguage Language)
{
    /// <summary>The language as the contract names it (<c>application/vnd.apache.avro;version=1.9.0</c>); none when it names none.</summary>
    internal string? Format { get; init; }

    /// <summary>The schema of the content of a message, found where it is declared.</summary>
    internal static MessageSchema OfContent(JsonNode message, EventReferences references) =>
        Of(references.Target(EventDocument.Member(message, "payload")), EventDocument.Words(message, "schemaFormat"));

    /// <summary>The schema of the headers of a message, found where it is declared.</summary>
    internal static MessageSchema OfHeaders(JsonNode message, EventReferences references) => Of(references.Target(EventDocument.Member(message, "headers")), null);

    /// <summary>The schema this node writes, or holds beside the name of its language.</summary>
    internal static MessageSchema Of(JsonNode? node, string? format) =>
        EventDocument.Words(node, "schemaFormat") is { } own ? new(EventDocument.Member(node, "schema"), LanguageOf(own)) { Format = own } : new(node, LanguageOf(format)) { Format = format };

    /// <summary>Whether it says something of what it describes: an empty one does not, nor a reference to nothing.</summary>
    internal bool SaysSomething(EventReferences references) => references.Target(Node) switch
    {
        JsonObject written => written.Count > 0,
        JsonArray choices => choices.Count > 0,
        JsonValue text => text.TryGetValue<string>(out var other) && !string.IsNullOrWhiteSpace(other),
        _ => false,
    };

    private static SchemaLanguage LanguageOf(string? format) => format switch
    {
        null => SchemaLanguage.Json,
        _ when format.Contains("avro", StringComparison.OrdinalIgnoreCase) => SchemaLanguage.Avro,
        _ when format.Contains("aai.asyncapi", StringComparison.OrdinalIgnoreCase) || format.Contains("schema+", StringComparison.OrdinalIgnoreCase)
            || format.Contains("oai.openapi", StringComparison.OrdinalIgnoreCase) => SchemaLanguage.Json,
        _ => SchemaLanguage.Other,
    };
}
