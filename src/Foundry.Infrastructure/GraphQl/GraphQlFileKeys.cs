using System.Text.Json.Nodes;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.GraphQl;

/// <summary>
/// The operation an example of an APIExamples file is of: the file names a query and a mutation by their name alone, which only the
/// text of the query tells apart; one that sends no query is read as a query. Any other key is the operation as the file names it.
/// </summary>
internal static class GraphQlFileKeys
{
    internal static OperationKey Of(string written, JsonNode? example) => Of(written, QueryOf(example));

    /// <summary>The same for the node of an example.</summary>
    internal static OperationKey Of(string written, YamlNode example) => Of(written, Member(Member(example, "request"), "body") switch
    {
        YamlScalarNode text => QueryOf(MessagePayload.Read(JsonValue.Create(text.Value ?? string.Empty)) as JsonObject),
        var body => (Member(body, "query") as YamlScalarNode)?.Value,
    });

    /// <summary>The body the example sends, one a person wrote as the text of its JSON included.</summary>
    internal static JsonObject? Sent(JsonNode? example) => ((example as JsonObject)?["request"] as JsonObject)?["body"] switch
    {
        JsonObject body => body,
        JsonValue text when text.TryGetValue<string>(out var written) => MessagePayload.Read(text) as JsonObject,
        _ => null,
    };

    internal static string? QueryOf(JsonNode? example) => QueryOf(Sent(example));

    private static string? QueryOf(JsonObject? body) => body?["query"] is JsonValue query && query.TryGetValue<string>(out var text) ? text : null;

    private static OperationKey Of(string written, string? query) => OperationKey.OfGraphQl(written, query?.TrimStart().StartsWith("mutation", StringComparison.Ordinal) is true);

    private static YamlNode? Member(YamlNode? node, string name) => node is YamlMappingNode members && members.Children.TryGetValue(new YamlScalarNode(name), out var member) ? member : null;
}
