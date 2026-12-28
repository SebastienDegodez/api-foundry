using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The call the tests of an SDK make on its mock (EP-007 AC-02): the first operation of the contract, in its order, with an
/// example its mock answers with a JSON body of a named schema and a status 2xx, whose request names the same example for
/// each parameter of its path and, when it has a JSON body, for that body of a named schema; written as the code Kiota
/// generates for it in a language (<see cref="KiotaSyntax"/>), <c>client.Payments["pay_31Fz9c"].Refunds.PostAsync(body)</c> in C#, the body read from the example by
/// its model (<c>RefundRequest</c>), the answer compared with the example once written back. None when no operation
/// has such an example.
/// </summary>
internal sealed record NominalCall(string Operation, string Example, string Builder, string Method, RequestBody? Body, int Status, string Answer)
{
    private const string Json = "application/json";

    private static readonly string[] Methods = ["get", "put", "post", "delete", "patch"];

    /// <summary>The first nominal call of this contract; none when it holds none, or cannot be read.</summary>
    public static NominalCall? Of(string contract, KiotaSyntax syntax)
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

        return Items(paths)
            .SelectMany(path => Operations(path.Item).SelectMany(operation => Calls(new ContractPaths(root, syntax), path.Path, path.Item, operation.Method, operation.Operation)))
            .FirstOrDefault();
    }

    private static IEnumerable<(string Path, YamlMappingNode Item)> Items(YamlMappingNode paths) =>
        paths.Children
            .Where(path => path.Key is YamlScalarNode && path.Value is YamlMappingNode)
            .Select(path => (((YamlScalarNode)path.Key).Value!, (YamlMappingNode)path.Value));

    private static IEnumerable<(string Method, YamlMappingNode Operation)> Operations(YamlMappingNode item) =>
        item.Children
            .Where(operation => operation.Key is YamlScalarNode { Value: { } method } && Methods.Contains(method) && operation.Value is YamlMappingNode)
            .Select(operation => (((YamlScalarNode)operation.Key).Value!, (YamlMappingNode)operation.Value));

    private static IEnumerable<NominalCall> Calls(ContractPaths paths, string path, YamlMappingNode item, string method, YamlMappingNode operation)
    {
        var (root, syntax) = paths;
        if (Member(operation, "responses") is not YamlMappingNode responses)
        {
            yield break;
        }

        foreach (var (status, response) in responses.Children.Select(pair => (StatusOf(pair.Key), Resolved(root, pair.Value))))
        {
            if (status is not (>= 200 and < 300) || JsonContent(response) is not { } content || Model(paths, Member(content, "schema")) is null)
            {
                continue;
            }

            foreach (var (name, answer) in Examples(content))
            {
                if (BuilderOf(paths, path, item, operation, name) is { } builder && BodyOf(paths, operation, name) is { } body)
                {
                    yield return new NominalCall(Text(Member(operation, "operationId")) ?? method.ToUpperInvariant() + " " + path, name, builder,
                        syntax.Method(method), body.Model is null ? null : body, status.Value, answer.ToJsonString());
                }
            }
        }
    }

    /// <summary>The request builders of the path, from the client: each literal segment, then each parameter given its example; none when the language writes one otherwise than known.</summary>
    private static string? BuilderOf(ContractPaths paths, string path, YamlMappingNode item, YamlMappingNode operation, string example)
    {
        var builder = new StringBuilder();
        var segments = Segments(path);
        for (var position = 0; position < segments.Length; position++)
        {
            var written = IsParameter(segments[position]) ? IndexedBy(paths, segments, position, Parameter(paths.Root, item, operation, segments[position]), example) : paths.Syntax.Segment(segments[position]);
            if (written is null)
            {
                return null;
            }

            builder.Append(written);
        }

        return builder.ToString();
    }

    private static string? IndexedBy(ContractPaths paths, string[] segments, int position, YamlMappingNode? parameter, string example)
    {
        var examples = Member(parameter, "examples") as YamlMappingNode;
        return Text(Member(Member(examples, example) as YamlMappingNode, "value")) is { } value && IndexerAt(paths, segments, position) is ({ } indexer, var names)
            ? paths.Syntax.Indexed(names, indexer, value)
            : null;
    }

    /// <summary>
    /// The indexer Kiota generates for the parameter at this position: one for every path that starts with the same segments,
    /// whatever the names of their parameters, which are told too. None when the operations of these paths do not all give it the same type.
    /// </summary>
    private static (KiotaIndexer? Indexer, IReadOnlyList<string> Names) IndexerAt(ContractPaths paths, string[] segments, int position)
    {
        var placed = Items((YamlMappingNode)Member(paths.Root, "paths")!)
            .Select(path => (Segments: Segments(path.Path), path.Item))
            .Where(path => path.Segments.Length > position && path.Segments.Take(position + 1).Zip(segments).All(pair => SamePlace(pair.First, pair.Second)))
            .ToList();
        var indexers = placed
            .SelectMany(path => Operations(path.Item).Select(operation => IndexerOf(paths.Root, Parameter(paths.Root, path.Item, operation.Operation, path.Segments[position]))))
            .Distinct()
            .ToList();
        return (indexers is [var indexer] ? indexer : null, [.. placed.Select(path => path.Segments[position].Trim('{', '}')).Distinct(StringComparer.Ordinal)]);
    }

    private static KiotaIndexer? IndexerOf(YamlMappingNode root, YamlMappingNode? parameter)
    {
        var schema = Resolved(root, Member(parameter, "schema")) as YamlMappingNode;
        var type = Member(schema, "type") switch
        {
            YamlSequenceNode types when types.Children.Where(type => Text(type) != "null").ToList() is [var single] => single,
            var declared => declared,
        };
        // Kiota types the indexer from the members of an anyOf or a oneOf, which a call cannot tell for sure.
        var chosen = Member(schema, "anyOf") ?? Member(schema, "oneOf");
        return chosen is not null || Member(schema, "$ref") is not null || type is YamlSequenceNode ? null : KiotaIndexers.Of(Text(type), Text(Member(schema, "format")));
    }

    /// <summary>The parameter of the path this segment names: the one of the operation, or the one its path gives every operation.</summary>
    private static YamlMappingNode? Parameter(YamlMappingNode root, YamlMappingNode item, YamlMappingNode operation, string segment) =>
        Parameters(root, operation).Concat(Parameters(root, item))
            .FirstOrDefault(parameter => Text(Member(parameter, "name")) == segment.Trim('{', '}') && Text(Member(parameter, "in")) == "path");

    private static string[] Segments(string path) => path.Split('/', StringSplitOptions.RemoveEmptyEntries);

    private static bool IsParameter(string segment) => segment.StartsWith('{');

    private static bool SamePlace(string segment, string other) => segment == other || (IsParameter(segment) && IsParameter(other));

    /// <summary>The body of the request of this example: none for an operation without body, a model and its JSON otherwise; null when it names no such example.</summary>
    private static RequestBody? BodyOf(ContractPaths paths, YamlMappingNode operation, string example)
    {
        if (Member(operation, "requestBody") is not { } declared)
        {
            return new RequestBody(null, string.Empty);
        }

        var content = JsonContent(Resolved(paths.Root, declared));
        var model = Model(paths, Member(content, "schema"));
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
    private static string? Model(ContractPaths paths, YamlNode? schema) =>
        Text(Member(schema as YamlMappingNode, "$ref")) is { } reference && reference.StartsWith("#/components/schemas/", StringComparison.Ordinal)
            && Member(Member(Member(paths.Root, "components") as YamlMappingNode, "schemas") as YamlMappingNode, reference[21..]) is YamlMappingNode found
            && Text(Member(found, "type")) is null or "object" && paths.Syntax.IsModel(found)
            ? paths.Syntax.Model(reference[21..])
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

/// <summary>The contract a nominal call is looked for in, and how the language of its client writes one.</summary>
internal sealed record ContractPaths(YamlMappingNode Root, KiotaSyntax Syntax);
