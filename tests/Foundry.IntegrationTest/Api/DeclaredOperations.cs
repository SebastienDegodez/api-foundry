using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Api.Shared;
using Foundry.Infrastructure.Yaml;
using Json.Schema;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.Api;

/// <summary>What the contract of the HTTP API declares of each operation, as JSON Schemas an answer is held against.</summary>
internal sealed class DeclaredOperations(IReadOnlyList<DeclaredOperation> operations)
{
    private const string Contents = "urn:foundry:contents";

    internal DeclaredOperation? Of(string method, string path) => operations.FirstOrDefault(operation => operation.Method == method && operation.Address.IsMatch(path));

    internal static DeclaredOperations Read(string file)
    {
        var yaml = new YamlStream();
        using var text = File.OpenText(file);
        yaml.Load(text);
        var document = (JsonObject)Json(yaml.Documents[0].RootNode)!;
        var definitions = new JsonObject(document["components"]!["schemas"]!.AsObject().Select(schema => KeyValuePair.Create(schema.Key, (JsonNode?)Schema(schema.Value!))));
        var options = new BuildOptions { SchemaRegistry = new SchemaRegistry() };
        var declared = (from path in document["paths"]!.AsObject()
                        from operation in path.Value!.AsObject()
                        where operation.Key is "get" or "post" or "put" or "patch" or "delete"
                        // The address the host chooses: the one with the fewest variables, then the longest text.
                        orderby path.Key.Count(character => character == '{'), path.Key.Length descending
                        select (operation.Key, Path: path.Key, Answers: operation.Value!["responses"]!.AsObject()
                            .Select(answer => (Status: answer.Key, Told: ToldBy(answer.Value!), Contents: ContentsOf(answer.Value!))).ToList())).ToList();
        _ = JsonSchema.FromText(new JsonObject { ["$id"] = Contents, ["$defs"] = definitions }.ToJsonString().Replace("#/components/schemas/", "#/$defs/", StringComparison.Ordinal), options);
        // Each schema is built here, before the tests that run side by side read it: the library builds none safely then.
        return new([.. declared.Select(one => new DeclaredOperation(one.Key.ToUpperInvariant(), one.Path, one.Answers.ToDictionary(
            answer => answer.Status,
            answer => new DeclaredAnswer(answer.Told, answer.Contents.ToDictionary(content => content.Type, content => SchemaNamed(content.Name))))))]);

        // The type of each content, and the name its schema takes among the definitions.
        List<(string Type, string Name)> ContentsOf(JsonNode answer) =>
            Referred(document, answer)["content"]?.AsObject().Select(content => (content.Key, Defined(content.Value!["schema"]!))).ToList() ?? [];

        string Defined(JsonNode schema)
        {
            var name = "content" + definitions.Count.ToString(CultureInfo.InvariantCulture);
            definitions[name] = Schema(schema);
            return name;
        }

        // What the answer says in words and in its lists of values, its examples left out.
        string ToldBy(JsonNode answer) => Schema(Referred(document, answer)).ToJsonString();

        JsonSchema SchemaNamed(string name) => JsonSchema.FromText($$"""{"$ref":"{{Contents}}#/$defs/{{name}}"}""", options);
    }

    private static JsonNode Referred(JsonNode document, JsonNode node) =>
        node["$ref"]?.GetValue<string>() is { } place ? place.Split('/')[1..].Aggregate(document, (at, name) => at[name]!) : node;

    /// <summary>The schema without the examples OpenAPI adds to those of JSON Schema; a field named so stays.</summary>
    private static JsonNode Schema(JsonNode node, bool ofFields = false) => node switch
    {
        JsonObject map => new JsonObject(map.Where(member => ofFields || member.Key != "example")
            .Select(member => KeyValuePair.Create(member.Key, member.Value is null ? null : (JsonNode?)Schema(member.Value, !ofFields && member.Key == "properties")))),
        JsonArray list => new JsonArray([.. list.Select(member => member is null ? null : Schema(member))]),
        _ => node.DeepClone(),
    };

    private static JsonNode? Json(YamlNode node) => node switch
    {
        YamlMappingNode map => new JsonObject(map.Children.Select(child => KeyValuePair.Create(((YamlScalarNode)child.Key).Value!, Json(child.Value)))),
        YamlSequenceNode list => new JsonArray([.. list.Children.Select(Json)]),
        YamlScalarNode scalar => CoreSchemaScalar.TypeOf(scalar) switch
        {
            CoreSchemaType.Null => null,
            CoreSchemaType.Boolean => JsonValue.Create(CoreSchemaScalar.Boolean(scalar.Value!)!.Value),
            CoreSchemaType.Integer or CoreSchemaType.Float => JsonNode.Parse(scalar.Value!),
            _ => JsonValue.Create(scalar.Value!),
        },
        _ => throw new ArgumentOutOfRangeException(nameof(node), node.NodeType, null),
    };
}

/// <summary>An answer of the contract: what it says, and the schema of each type of content.</summary>
internal sealed record DeclaredAnswer(string Told, IReadOnlyDictionary<string, JsonSchema> Contents);

/// <summary>An operation of the contract, with its answers by status: it tells what differs from it.</summary>
internal sealed class DeclaredOperation(string method, string path, IReadOnlyDictionary<string, DeclaredAnswer> answers)
{
    private const int Shown = 600;

    internal string Method => method;

    internal Regex Address { get; } = new("^" + Regex.Replace(Regex.Escape(path), @"\\\{\w+}", "[^/]+") + "/?$", RegexOptions.CultureInvariant);

    /// <summary>
    /// What an answer has that the contract does not say; null when the contract says it all. A failure nobody foresaw (500) is not looked at. A refusal without
    /// content is not one either when it is about who asks: the host refuses so who did not sign in.
    /// </summary>
    internal string? Difference(int status, string? type, byte[] body)
    {
        if (status == 500)
        {
            return null;
        }

        if (!answers.TryGetValue(status.ToString(CultureInfo.InvariantCulture), out var declared))
        {
            return Told($"{status} is not declared", body);
        }

        if (body.Length == 0)
        {
            return (status is < 300 or 400 or 408 or 413 or 415 or 422) && declared.Contents.Count > 0 ? Told($"{status} answers nothing", body) : null;
        }

        var bare = type?.Split(';')[0] ?? string.Empty;
        if (!declared.Contents.TryGetValue(bare, out var schema))
        {
            return Told($"{status} answers {bare}, declared as {string.Join(", ", declared.Contents.Keys)}", body);
        }

        return bare.EndsWith("json", StringComparison.Ordinal) && Broken(declared, schema, bare, body) is { } broken ? Told($"{status} {broken}", body) : null;
    }

    /// <summary>Each rule of the schema the JSON breaks, by its place in the JSON; or the reason of a refusal the contract does not name.</summary>
    private static string? Broken(DeclaredAnswer declared, JsonSchema schema, string type, byte[] body)
    {
        using var json = JsonDocument.Parse(body);
        var results = schema.Evaluate(json.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List, RequireFormatValidation = true });
        if (!results.IsValid)
        {
            return string.Join("; ", from detail in results.Details ?? []
                                     from error in detail.Errors ?? new Dictionary<string, string>()
                                     select $"{detail.InstanceLocation}: {error.Value}");
        }

        return type == Refusal.MediaType && json.RootElement.GetProperty("reason").GetString() is { } reason && !Regex.IsMatch(declared.Told, $@"\b{reason}\b")
            ? $"{reason} is not named"
            : null;
    }

    private string Told(string difference, byte[] body) => $"{method} {path}: {difference}: {Encoding.UTF8.GetString(body.AsSpan(0, Math.Min(body.Length, Shown)))}";
}
