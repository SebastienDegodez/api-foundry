using System.Text.Json.Nodes;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// A proposed YAML (or JSON) file read as the JSON a consumer would see: its scalars are typed by YAML 1.2's core schema
/// (<see cref="CoreSchemaScalar"/>), a quoted one is a string. The text is hostile input: its size, depth and nodes are bounded
/// before any tree exists, a key written twice, a second document, a key that is no scalar and an alias that expands past
/// the budget are refused. The refusal is a sentence a person can read, never an exception.
/// </summary>
internal sealed record YamlDocument(JsonNode? Tree, string? Unreadable)
{
    private const int ExpandedNodes = 1_000_000;

    internal static YamlDocument Read(string text) => Read(text, ExpandedNodes);

    /// <summary>Reads the text within a node budget of its own, for a reader whose documents are small (an Arazzo file).</summary>
    internal static YamlDocument Read(string text, int expandedNodes)
    {
        if (!ContractGuard.IsWithinLimits(text))
        {
            return new YamlDocument(null, "the document is too large or too deeply nested");
        }

        try
        {
            var stream = BoundedYamlStream.Create();
            using (var reader = new StringReader(text))
            {
                stream.Load(reader);
            }

            if (stream.Documents.Count == 0)
            {
                return new YamlDocument(null, "the file is empty");
            }

            var budget = new[] { expandedNodes };
            return new YamlDocument(Node(stream.Documents[0].RootNode, budget, 0), null);
        }
        catch (Exception unreadable) when (unreadable is YamlException or ArgumentException or InvalidOperationException or InvalidDataException)
        {
            return new YamlDocument(null, unreadable.Message);
        }
    }

    private static JsonNode? Node(YamlNode node, int[] budget, int depth)
    {
        if (depth > ReadingLimits.Depth)
        {
            throw new InvalidDataException("the document is nested too deeply");
        }

        if (--budget[0] < 0)
        {
            throw new InvalidDataException("the document expands to too many nodes");
        }

        return node switch
        {
            YamlMappingNode mapping => Mapping(mapping, budget, depth),
            YamlSequenceNode sequence => new JsonArray([.. sequence.Children.Select(child => Node(child, budget, depth + 1))]),
            YamlScalarNode scalar => Scalar(scalar),
            _ => throw new InvalidDataException("an unknown node"),
        };
    }

    private static JsonObject Mapping(YamlMappingNode mapping, int[] budget, int depth)
    {
        var members = new JsonObject();
        foreach (var member in mapping.Children)
        {
            var key = member.Key as YamlScalarNode ?? throw new InvalidDataException("a key is not a scalar");
            members.Add(key.Value ?? string.Empty, Node(member.Value, budget, depth + 1));
        }

        return members;
    }

    /// <summary>
    /// A scalar typed by YAML 1.2's core schema (<see cref="CoreSchemaScalar"/>), as JSON can hold it. JSON has no infinity
    /// and no NaN: a non-finite float (<c>.inf</c>, <c>-.inf</c>, <c>.nan</c>, or <c>1e400</c>, past a double) stays the
    /// string written, as does a hexadecimal or octal integer past a long and a tagged scalar its value does not fit
    /// (<c>!!int soon</c>, <c>!!int 1.5</c>). A decimal number keeps every written digit, at any size: the JSON number is
    /// the text as written (<c>1e-50</c>, <c>-0.0</c>, a 30-digit integer), only respelled for JSON (<c>+.5</c> is <c>0.5</c>).
    /// </summary>
    private static JsonValue? Scalar(YamlScalarNode scalar)
    {
        var text = scalar.Value ?? string.Empty;
        return CoreSchemaScalar.TypeOf(scalar) switch
        {
            CoreSchemaType.Null => null,
            CoreSchemaType.Boolean when CoreSchemaScalar.Boolean(text) is { } truth => JsonValue.Create(truth),
            CoreSchemaType.Integer when CoreSchemaScalar.Integer(text) is { } whole => JsonValue.Create(whole),
            CoreSchemaType.Integer when CoreSchemaScalar.JsonNumber(text, whole: true) is { } number => Number(number),
            CoreSchemaType.Float when CoreSchemaScalar.Float(text) is { } value && double.IsFinite(value)
                && CoreSchemaScalar.JsonNumber(text, whole: false) is { } number => Number(number),
            _ => JsonValue.Create(text),
        };
    }

    /// <summary>The JSON number as written: parsed, not converted, so no digit is lost.</summary>
    private static JsonValue Number(string json) => (JsonValue)JsonNode.Parse(json)!;
}
