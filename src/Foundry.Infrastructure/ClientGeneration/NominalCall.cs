using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The call the tests of an SDK make on its mock (EP-007 AC-02): the first operation of the contract, in its order, with an
/// example its mock answers with a JSON body of a named schema and a status 2xx, whose request names the same example for
/// each parameter of its path and, when it has a JSON body, for that body of a named schema; written as the code Kiota
/// generates for it in C#: <c>client.Payments["pay_31Fz9c"].Refunds.PostAsync(body)</c>, the body read from the example by
/// its model (<c>Models.RefundRequest</c>), the answer compared with the example once written back. None when no operation
/// has such an example.
/// </summary>
internal sealed record NominalCall(string Operation, string Example, string Builder, string Method, RequestBody? Body, int Status, string Answer)
{
    private const string Json = "application/json";

    private static readonly string[] Methods = ["get", "put", "post", "delete", "patch"];

    /// <summary>The first nominal call of this contract; none when it holds none, or cannot be read.</summary>
    public static NominalCall? Of(string contract)
    {
        var stream = BoundedYamlStream.Create();
        try
        {
            stream.Load(new StringReader(contract));
        }
        catch (YamlException)
        {
            return null;
        }

        if (stream.Documents is not [{ RootNode: YamlMappingNode root }] || Member(root, "paths") is not YamlMappingNode paths)
        {
            return null;
        }

        return paths.Children
            .Where(path => path.Key is YamlScalarNode && path.Value is YamlMappingNode)
            .SelectMany(path => Calls(root, ((YamlScalarNode)path.Key).Value!, (YamlMappingNode)path.Value))
            .FirstOrDefault();
    }

    private static IEnumerable<NominalCall> Calls(YamlMappingNode root, string path, YamlMappingNode item) =>
        item.Children
            .Where(operation => operation.Key is YamlScalarNode { Value: { } method } && Methods.Contains(method) && operation.Value is YamlMappingNode)
            .SelectMany(operation => Calls(root, path, item, ((YamlScalarNode)operation.Key).Value!, (YamlMappingNode)operation.Value));

    private static IEnumerable<NominalCall> Calls(YamlMappingNode root, string path, YamlMappingNode item, string method, YamlMappingNode operation)
    {
        if (Member(operation, "responses") is not YamlMappingNode responses)
        {
            yield break;
        }

        foreach (var (status, response) in responses.Children.Select(pair => (StatusOf(pair.Key), Resolved(root, pair.Value))))
        {
            if (status is not (>= 200 and < 300) || JsonContent(response) is not { } content || Model(root, Member(content, "schema")) is null)
            {
                continue;
            }

            foreach (var (name, answer) in Examples(content))
            {
                if (BuilderOf(root, path, item, operation, name) is { } builder && BodyOf(root, operation, name) is { } body)
                {
                    yield return new NominalCall(Text(Member(operation, "operationId")) ?? method.ToUpperInvariant() + " " + path, name, builder,
                        char.ToUpperInvariant(method[0]) + method[1..] + "Async", body.Model is null ? null : body, status.Value, answer.ToJsonString());
                }
            }
        }
    }

    /// <summary>The request builders of the path, from the client: each literal segment a property, each parameter an indexer given its example.</summary>
    private static string? BuilderOf(YamlMappingNode root, string path, YamlMappingNode item, YamlMappingNode operation, string example)
    {
        var parameters = Parameters(root, item).Concat(Parameters(root, operation)).ToList();
        var builder = new StringBuilder();
        foreach (var segment in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!segment.StartsWith('{'))
            {
                builder.Append('.').Append(Symbol(segment));
                continue;
            }

            var parameter = parameters.FirstOrDefault(parameter => Text(Member(parameter, "name")) == segment.Trim('{', '}') && Text(Member(parameter, "in")) == "path");
            var value = Member(Member(Member(parameter, "examples") as YamlMappingNode, example) as YamlMappingNode, "value") as YamlScalarNode;
            if (value?.Value is null || Index(root, parameter!, value) is not { } index)
            {
                return null;
            }

            builder.Append('[').Append(index).Append(']');
        }

        return builder.ToString();
    }

    /// <summary>
    /// The index of a parameter of the path as the indexer Kiota generates for it takes it: a number for an integer, so that the
    /// indexer of a text Kiota marks obsolete is not called; a C# string otherwise. None for an integer whose example is not one.
    /// </summary>
    private static string? Index(YamlMappingNode root, YamlMappingNode parameter, YamlScalarNode value)
    {
        if (Text(Member(Resolved(root, Member(parameter, "schema")) as YamlMappingNode, "type")) != "integer")
        {
            return JsonValue.Create(value.Value!).ToJsonString();
        }

        return CoreSchemaScalar.TypeOf(value) == CoreSchemaType.Integer && CoreSchemaScalar.Integer(value.Value!) is { } number
            ? number.ToString(CultureInfo.InvariantCulture)
            : null;
    }

    /// <summary>The body of the request of this example: none for an operation without body, a model and its JSON otherwise; null when it names no such example.</summary>
    private static RequestBody? BodyOf(YamlMappingNode root, YamlMappingNode operation, string example)
    {
        if (Member(operation, "requestBody") is not { } declared)
        {
            return new RequestBody(null, string.Empty);
        }

        var content = JsonContent(Resolved(root, declared));
        var model = Model(root, Member(content, "schema"));
        return model is not null && Examples(content).FirstOrDefault(found => found.Name == example) is { Value: { } value }
            ? new RequestBody(model, value.ToJsonString())
            : null;
    }

    private static IEnumerable<(string Name, JsonNode Value)> Examples(YamlMappingNode? content) =>
        Member(content, "examples") is YamlMappingNode examples
            ? examples.Children
                .Where(pair => pair.Key is YamlScalarNode && Member(pair.Value as YamlMappingNode, "value") is YamlMappingNode)
                .Select(pair => (((YamlScalarNode)pair.Key).Value!, JsonOf(Member((YamlMappingNode)pair.Value, "value")!)!))
            : [];

    private static IEnumerable<YamlMappingNode> Parameters(YamlMappingNode root, YamlMappingNode owner) =>
        Member(owner, "parameters") is YamlSequenceNode parameters ? parameters.Children.Select(parameter => Resolved(root, parameter)).OfType<YamlMappingNode>() : [];

    private static YamlMappingNode? JsonContent(YamlNode? owner) => Member(Member(owner as YamlMappingNode, "content") as YamlMappingNode, Json) as YamlMappingNode;

    /// <summary>The model Kiota generates for a schema named in the components (<c>RefundRequest</c>); none for another schema.</summary>
    private static string? Model(YamlMappingNode root, YamlNode? schema) =>
        Text(Member(schema as YamlMappingNode, "$ref")) is { } reference && reference.StartsWith("#/components/schemas/", StringComparison.Ordinal)
            && Member(Member(Member(root, "components") as YamlMappingNode, "schemas") as YamlMappingNode, reference[21..]) is YamlMappingNode found
            && Text(Member(found, "type")) is null or "object"
            ? Symbol(reference[21..])
            : null;

    /// <summary>A node, or the one its local <c>$ref</c> names.</summary>
    private static YamlNode? Resolved(YamlMappingNode root, YamlNode? node)
    {
        if (Text(Member(node as YamlMappingNode, "$ref")) is not { } reference || !reference.StartsWith("#/", StringComparison.Ordinal))
        {
            return node;
        }

        YamlNode? found = root;
        foreach (var name in reference[2..].Split('/'))
        {
            found = Member(found as YamlMappingNode, name.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal));
        }

        return found;
    }

    /// <summary>A name as Kiota writes it in C#: each run of letters and digits starting with a capital.</summary>
    internal static string Symbol(string name) =>
        string.Concat(name.Split(Separators(name), StringSplitOptions.RemoveEmptyEntries).Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

    /// <summary>A name as a C# identifier: its <see cref="Symbol"/>, after an underscore when it would start with a digit.</summary>
    internal static string Identifier(string name) => Symbol(name) is { Length: > 0 } symbol && char.IsAsciiDigit(symbol[0]) ? "_" + symbol : Symbol(name);

    private static char[] Separators(string name) => [.. name.Where(character => !char.IsAsciiLetterOrDigit(character)).Distinct()];

    private static int? StatusOf(YamlNode key) =>
        int.TryParse((key as YamlScalarNode)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var status) ? status : null;

    private static YamlNode? Member(YamlMappingNode? node, string name) =>
        node is not null && node.Children.TryGetValue(new YamlScalarNode(name), out var value) ? value : null;

    private static string? Text(YamlNode? node) => (node as YamlScalarNode)?.Value;

    /// <summary>A YAML node as JSON, its scalars typed by YAML's core schema.</summary>
    private static JsonNode? JsonOf(YamlNode node) => node switch
    {
        YamlMappingNode mapping => new JsonObject(mapping.Children
            .Where(pair => pair.Key is YamlScalarNode)
            .Select(pair => KeyValuePair.Create(((YamlScalarNode)pair.Key).Value!, JsonOf(pair.Value)))),
        YamlSequenceNode sequence => new JsonArray([.. sequence.Children.Select(JsonOf)]),
        YamlScalarNode scalar => Scalar(scalar),
        _ => null,
    };

    private static JsonValue? Scalar(YamlScalarNode scalar) => CoreSchemaScalar.TypeOf(scalar) switch
    {
        CoreSchemaType.Null => null,
        CoreSchemaType.Boolean => JsonValue.Create(CoreSchemaScalar.Boolean(scalar.Value!)),
        CoreSchemaType.Integer => JsonValue.Create(CoreSchemaScalar.Integer(scalar.Value!)),
        CoreSchemaType.Float => JsonValue.Create(double.Parse(scalar.Value!, CultureInfo.InvariantCulture)),
        _ => JsonValue.Create(scalar.Value),
    };
}

/// <summary>The body of a nominal call: the model Kiota generates for it, and the JSON of the example.</summary>
internal sealed record RequestBody(string? Model, string Json);
