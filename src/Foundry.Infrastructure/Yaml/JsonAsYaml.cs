using System.Text.Json;
using Foundry.Infrastructure.OpenApi;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Yaml;

/// <summary>
/// The YAML node of a JSON value, as the APIExamples files of Foundry write it: objects and arrays in block style (empty
/// ones in flow style), a number with the digits it was written with, a string quoted whenever a YAML reader (1.1 or 1.2)
/// could read it as another type. A node tree, no reflection serializer: Native AOT safe.
/// </summary>
internal static class JsonAsYaml
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "true", "false", "null", "yes", "no", "on", "off", "y", "n",
    };

    /// <summary>JSON is read as deep as a contract may be (<see cref="ReadingLimits.Depth"/>), as the conformance check reads it.</summary>
    internal static readonly JsonDocumentOptions Reading = new() { MaxDepth = ReadingLimits.Depth };

    /// <summary>The YAML of the JSON <paramref name="json"/>; <see langword="null"/> when it is not wholly JSON.</summary>
    internal static YamlNode? Parsed(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, Reading);
            return Node(document.RootElement);
        }
        catch (Exception notJson) when (notJson is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    internal static YamlNode Node(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => Members(element),
        JsonValueKind.Array => Elements(element),
        JsonValueKind.String => Text(element.GetString() ?? string.Empty),
        JsonValueKind.Number => new YamlScalarNode(Number(element.GetRawText())),
        _ => new YamlScalarNode(element.GetRawText()),
    };

    /// <summary>A string stays a string: quoted whenever a YAML reader (1.1 or 1.2) could read it as another type.</summary>
    internal static YamlScalarNode Text(string text) =>
        new(text) { Style = IsPlainText(text) ? ScalarStyle.Plain : ScalarStyle.DoubleQuoted };

    /// <summary>A number as YAML 1.1 reads it too: an exponent needs a dot in the mantissa and a sign (<c>1e3</c> is <c>1.0e+3</c>).</summary>
    private static string Number(string raw)
    {
        var exponent = raw.AsSpan().IndexOfAny('e', 'E');
        if (exponent < 0)
        {
            return raw;
        }

        var mantissa = raw[..exponent];
        var digits = raw[(exponent + 1)..];
        return (mantissa.Contains('.', StringComparison.Ordinal) ? mantissa : mantissa + ".0")
            + raw[exponent]
            + (digits[0] is '+' or '-' ? digits : "+" + digits);
    }

    private static YamlMappingNode Members(JsonElement element)
    {
        if (!element.EnumerateObject().Any())
        {
            return new YamlMappingNode { Style = MappingStyle.Flow };
        }

        var node = new YamlMappingNode();
        foreach (var member in element.EnumerateObject())
        {
            node.Children[Text(member.Name)] = Node(member.Value);
        }

        return node;
    }

    private static YamlSequenceNode Elements(JsonElement element)
    {
        var node = new YamlSequenceNode();
        foreach (var item in element.EnumerateArray())
        {
            node.Add(Node(item));
        }

        return node.Children.Count == 0 ? new YamlSequenceNode { Style = SequenceStyle.Flow } : node;
    }

    private static bool IsPlainText(string text) =>
        text.Length > 0
        && char.IsAsciiLetter(text[0])
        && text[^1] != ' '
        && text.All(character => char.IsAsciiLetterOrDigit(character) || " _-./@(){}+=,".Contains(character, StringComparison.Ordinal))
        && !Reserved.Contains(text);
}
