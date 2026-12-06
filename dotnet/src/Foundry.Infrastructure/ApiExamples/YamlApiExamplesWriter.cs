using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Writes examples as an APIExamples <c>v1alpha1</c> file of Microcks: block style, operations keyed <c>VERB /path</c>,
/// <c>response.status</c> as a string, request parameters and bodies and response bodies as the YAML of their JSON, a
/// number with the digits it was written with, the examples in the order they are given. A YAML node tree is built and
/// emitted: no reflection serializer, so the writer is Native AOT safe.
/// </summary>
public sealed class YamlApiExamplesWriter : IApiExamplesWriterGateway
{
    private const string Version = "mocks.microcks.io/v1alpha1";
    private const string Kind = "APIExamples";

    private static readonly EmitterSettings Settings = EmitterSettings.Default
        .WithBestWidth(int.MaxValue)
        .WithIndentedSequences();

    public string Write(ApiIdentity api, ExampleSet examples)
    {
        var operations = new YamlMappingNode();
        foreach (var example in examples.Stream())
        {
            Operation(operations, example.Operation().Value).Add(Key(example.Name()), Exchange(example));
        }

        var file = new YamlMappingNode
        {
            { Key("apiVersion"), Text(Version) },
            { Key("kind"), Text(Kind) },
            { Key("metadata"), new YamlMappingNode { { Key("name"), Text(api.Name.Value) }, { Key("version"), Text(api.Version.Value) } } },
            { Key("operations"), operations },
        };
        using var writer = new StringWriter();
        new YamlStream(new YamlDocument(file)).Save(new Emitter(writer, Settings), false);
        return writer.ToString();
    }

    private static YamlMappingNode Operation(YamlMappingNode operations, string key)
    {
        var name = Key(key);
        if (operations.Children.TryGetValue(name, out var existing))
        {
            return (YamlMappingNode)existing;
        }

        var created = new YamlMappingNode();
        operations.Add(name, created);
        return created;
    }

    private static YamlMappingNode Exchange(Example example) =>
        new() { { Key("request"), Request(example.Request()) }, { Key("response"), Response(example.Response()) } };

    private static YamlMappingNode Request(ExampleRequest request)
    {
        var node = new YamlMappingNode();
        if (!request.Parameters.IsEmpty())
        {
            var parameters = new YamlMappingNode();
            request.Parameters.ForEach((name, value) => parameters.Children[Key(name)] = Value(value));
            node.Add(Key("parameters"), parameters);
        }

        if (request.Body is { } body)
        {
            node.Add(Key("body"), Value(body));
        }

        return node.Children.Count == 0 ? new YamlMappingNode { Style = MappingStyle.Flow } : node;
    }

    private static YamlMappingNode Response(ExampleResponse response)
    {
        var node = new YamlMappingNode { { Key("status"), Text(response.Status) } };
        if (response.Payload is { } payload)
        {
            node.Add(Key("mediaType"), Text(payload.MediaType.Value));
            if (payload.Body is { } body)
            {
                node.Add(Key("body"), Value(body));
            }
        }

        return node;
    }

    /// <summary>The value as the YAML of its JSON; a body observed in traffic that its media type calls JSON but is not, as the text it was (E2.3).</summary>
    private static YamlNode Value(ExampleValue value)
    {
        try
        {
            using var document = JsonDocument.Parse(value.Json);
            return Node(document.RootElement);
        }
        catch (Exception notJson) when (notJson is JsonException or InvalidOperationException)
        {
            return Text(value.Json);
        }
    }

    private static YamlNode Node(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => Members(element),
        JsonValueKind.Array => Elements(element),
        JsonValueKind.String => Text(element.GetString() ?? string.Empty),
        JsonValueKind.Number => new YamlScalarNode(Number(element.GetRawText())),
        _ => new YamlScalarNode(element.GetRawText()),
    };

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
            node.Children[Key(member.Name)] = Node(member.Value);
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

    private static YamlScalarNode Key(string text) => Text(text);

    /// <summary>A string stays a string: quoted whenever a YAML reader (1.1 or 1.2) could read it as another type.</summary>
    private static YamlScalarNode Text(string text) =>
        new(text) { Style = IsPlainText(text) ? ScalarStyle.Plain : ScalarStyle.DoubleQuoted };

    private static bool IsPlainText(string text) =>
        text.Length > 0
        && char.IsAsciiLetter(text[0])
        && text[^1] != ' '
        && text.All(character => char.IsAsciiLetterOrDigit(character) || " _-./@(){}+=,".Contains(character, StringComparison.Ordinal))
        && !Reserved.Contains(text);

    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "true", "false", "null", "yes", "no", "on", "off", "y", "n",
    };
}
