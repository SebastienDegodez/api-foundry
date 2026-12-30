using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.AsyncApi;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>The schemas of an AsyncAPI document, read as JSON, as the nodes the fields of a contract are read from: each part becomes one node, however many refer to it.</summary>
internal sealed class SchemaNodes(EventReferences references)
{
    private readonly Dictionary<JsonNode, YamlNode> known = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<YamlNode, YamlNode?> targets = new(ReferenceEqualityComparer.Instance);

    /// <summary>The part as a node; none for no part.</summary>
    internal YamlNode? Of(JsonNode? part) => part is null ? null : known.TryGetValue(part, out var node) ? node : known[part] = Written(part);

    /// <summary>What the reference this node holds names in the document; none when it names nothing of it.</summary>
    internal YamlNode? Named(YamlNode reference) =>
        targets.TryGetValue(reference, out var target) ? target
        : targets[reference] = ShapeNodes.Text((reference as YamlMapping)?.Value("$ref")) is { } name ? Of(references.At(name)) : null;

    private YamlNode Written(JsonNode part)
    {
        switch (part)
        {
            case JsonObject members:
                var mapping = new YamlMapping(0);
                mapping.Entries.AddRange(members.Select(member => KeyValuePair.Create<YamlNode, YamlNode>(new YamlScalar(member.Key, 0), Child(member.Value))));
                return mapping;
            case JsonArray items:
                var sequence = new YamlSequence(0);
                sequence.Items.AddRange(items.Select(Child));
                return sequence;
            default:
                var isText = part.GetValueKind() is JsonValueKind.String;
                return new YamlScalar(isText ? part.GetValue<string>() : part.ToJsonString(), 0, !isText);
        }
    }

    private YamlNode Child(JsonNode? part) => Of(part) ?? new YamlScalar("null", 0, true);
}
