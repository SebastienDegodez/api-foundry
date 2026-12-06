using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.OpenApi;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// A proposed YAML file read as the JSON a consumer would see: a plain scalar is a number, a boolean or null when it looks
/// like one (YAML core schema), a quoted one is a string. The text is hostile input: its size, depth and nodes are bounded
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
            var stream = new YamlStream();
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

    private static JsonValue? Scalar(YamlScalarNode scalar)
    {
        var text = scalar.Value ?? string.Empty;
        if (scalar.Style != ScalarStyle.Plain)
        {
            return JsonValue.Create(text);
        }

        return text switch
        {
            "" or "~" or "null" or "Null" or "NULL" => null,
            "true" or "True" or "TRUE" => JsonValue.Create(true),
            "false" or "False" or "FALSE" => JsonValue.Create(false),
            _ when long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var whole) => JsonValue.Create(whole),
            _ when IsDecimalNumber(text) && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) => JsonValue.Create(number),
            _ when IsDecimalNumber(text) && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var floating) && double.IsFinite(floating) => JsonValue.Create(floating),
            _ => JsonValue.Create(text),
        };
    }

    /// <summary>Digits with an optional sign, point and exponent: what YAML's core schema reads as a float; not <c>Infinity</c>, <c>NaN</c> or a thousands separator.</summary>
    private static bool IsDecimalNumber(string text) =>
        text.Length > 0 && text.All(character => char.IsAsciiDigit(character) || character is '+' or '-' or '.' or 'e' or 'E')
        && text.Any(char.IsAsciiDigit);
}
