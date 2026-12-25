using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Yaml;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The examples of a mock (FR-604, FR-602), read against the contract written for it: a parameter, a header or a field of a
/// body the contract does not declare is not copied, so that what is masked is never answered, wherever the example wrote it;
/// a body no schema describes is left out. An example one of whose texts, its name included, still names what a partner may not
/// read is withheld whole, the names of the parameters and of the fields the contract declares excepted, which it tells anyway: no part of it could be cut without telling that something was. So is an example whose body is not
/// JSON where a field is masked, since nothing tells the field in it.
/// </summary>
internal sealed partial class PartnerMockExamples(PartnerMockSchemas schemas)
{
    private const int DepthLimit = 64;

    /// <summary>The examples by operation then by name, as an APIExamples file of Microcks holds them, and how many there are.</summary>
    internal (JsonObject Operations, int Count) Of(IReadOnlyList<PartnerMockOperationWriter> written)
    {
        var operations = new JsonObject();
        var count = 0;
        foreach (var operation in written)
        {
            var examples = new JsonObject();
            foreach (var example in operation.Operation.Examples)
            {
                if (Example(operation, example) is { } kept)
                {
                    examples[example.Example] = kept;
                }
            }

            if (examples.Count > 0)
            {
                operations[operation.Operation.Key.Value] = examples;
                count += examples.Count;
            }
        }

        return (operations, count);
    }

    private JsonObject? Example(PartnerMockOperationWriter operation, ImportedExampleRequest example)
    {
        // An example whose answer was not kept yet says nothing the mock could answer.
        if (example.Response is not { } answer || operation.Operation.Tells(example.Example))
        {
            return null;
        }

        var free = new List<string>();
        var request = new JsonObject();
        Add(request, "parameters", ParametersOf(operation, example));
        Add(request, "headers", Declared(operation, "header", example.Headers));
        var response = new JsonObject { ["status"] = answer.Status };
        if (!Body(operation, "body", example.Body, operation.RequestContent, request, free) || !Body(operation, MaskableField.PlaceOf(answer.Status), answer.Body, operation.ResponseContent(answer.Status), response, free))
        {
            return null;
        }

        var kept = new JsonObject { ["request"] = request, ["response"] = response };
        return Values(kept).Concat(free).Any(operation.Operation.Tells) ? null : kept;
    }

    /// <summary>The parameters of the path then those of the query the contract declares, with the values of the example.</summary>
    private static JsonObject ParametersOf(PartnerMockOperationWriter operation, ImportedExampleRequest example)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (template, value) in operation.Path.Split('/').Zip(example.Path.Split('/')))
        {
            Match(template, value, values);
        }

        var parameters = Declared(operation, "path", values);
        var query = example.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split('=', 2))
            .GroupBy(pair => Unescaped(pair[0]), pair => pair.Length == 2 ? Unescaped(pair[1]) : string.Empty).ToDictionary(pair => pair.Key, pair => pair.First());
        foreach (var (name, value) in Declared(operation, "query", query).ToList())
        {
            parameters[name] = value?.DeepClone();
        }

        return parameters;
    }

    private static void Match(string template, string value, Dictionary<string, string> values)
    {
        var names = PathParameter().Matches(template).Select(name => name.Groups[1].Value).ToList();
        var pattern = "\\A" + string.Join("(.*?)", PathParameter().Split(template).Where((_, index) => index % 2 == 0).Select(Regex.Escape)) + "\\z";
        var matched = names.Count == 0 ? System.Text.RegularExpressions.Match.Empty : Regex.Match(value, pattern, RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        for (var index = 0; matched.Success && index < names.Count; index++)
        {
            values[names[index]] = Unescaped(matched.Groups[index + 1].Value);
        }
    }

    private static JsonObject Declared(PartnerMockOperationWriter operation, string place, IReadOnlyDictionary<string, string> values)
    {
        var kept = new JsonObject();
        foreach (var (_, name) in operation.Parameters.Where(parameter => parameter.Place == place))
        {
            if (values.FirstOrDefault(value => string.Equals(value.Key, name, place == "header" ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) is { Key: not null, Value: var value })
            {
                kept[name] = value;
            }
        }

        return kept;
    }

    /// <summary>Copies what the contract declares of a body into its message; false when the example cannot be told without what is masked.</summary>
    private bool Body(PartnerMockOperationWriter operation, string place, string text, JsonObject? content, JsonObject message, List<string> free)
    {
        if (text.Length == 0 || content is null || content.Count == 0)
        {
            return true;
        }

        var json = Parsed(text);
        var (type, media) = content.FirstOrDefault(media => json is not null && media.Key.Contains("json", StringComparison.OrdinalIgnoreCase)) is { Key: not null } matching ? matching : content.First();
        if (media?["schema"] is not { } schema)
        {
            return true;
        }

        if (json is null && operation.Operation.Masks.Any(mask => mask.Part is MaskedField field && field.Field.Place == place))
        {
            return false;
        }

        if ((json is null ? JsonValue.Create(text) : Kept(json, Alternatives(schema), free, 0)) is { } kept)
        {
            message["mediaType"] = message.ContainsKey("status") ? type : null;
            message["body"] = kept;
        }

        if (message["mediaType"] is null)
        {
            message.Remove("mediaType");
        }

        return true;
    }

    /// <summary>What these schemas declare of a value: the declared properties of an object, the items of an array, a plain value as it is; the names of its members the contract leaves free are added to <paramref name="free"/>.</summary>
    private JsonNode? Kept(JsonNode? value, IReadOnlyList<JsonNode> declared, List<string> free, int depth)
    {
        if (depth > DepthLimit)
        {
            return null;
        }

        if (value is JsonArray array)
        {
            var items = Under(declared, "items");
            return new JsonArray([.. array.Select(item => Kept(item, items, free, depth + 1))]);
        }

        if (value is not JsonObject members)
        {
            return value?.DeepClone();
        }

        // A schema that is « true » declares whatever is there.
        if (declared.Any(schema => schema is JsonValue))
        {
            free.AddRange(NamesIn(members));
            return members.DeepClone();
        }

        var kept = new JsonObject();
        foreach (var (name, member) in members)
        {
            var properties = declared.Select(schema => (schema["properties"] as JsonObject)?[name]).OfType<JsonNode>().SelectMany(Alternatives).ToList();
            var schemasOf = properties.Count > 0 ? properties : Under(declared, "additionalProperties");
            if (schemasOf.Count > 0)
            {
                free.AddRange(properties.Count == 0 ? [name] : []);
                kept[name] = Kept(member, schemasOf, free, depth + 1);
            }
        }

        return kept;
    }

    private List<JsonNode> Under(IReadOnlyList<JsonNode> declared, string keyword) =>
        [.. declared.OfType<JsonObject>().Select(schema => schema[keyword]).OfType<JsonNode>().SelectMany(Alternatives)];

    /// <summary>A schema, followed, and every one it combines; none for the schema that takes nothing.</summary>
    private List<JsonNode> Alternatives(JsonNode schema)
    {
        var found = new List<JsonNode>();
        var pending = new Stack<JsonNode>([schema]);
        while (pending.TryPop(out var next))
        {
            if (schemas.Followed(next) is not { } followed || followed is JsonValue closed && !closed.GetValue<bool>() || found.Contains(followed, ReferenceEqualityComparer.Instance))
            {
                continue;
            }

            found.Add(followed);
            foreach (var member in (string[])["oneOf", "anyOf", "allOf"])
            {
                ((followed as JsonObject)?[member] as JsonArray)?.OfType<JsonNode>().ToList().ForEach(pending.Push);
            }
        }

        return found;
    }

    private static JsonNode? Parsed(string text)
    {
        try
        {
            return JsonNode.Parse(text, documentOptions: JsonAsYaml.Reading);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Every text a message has as a value.</summary>
    private static IEnumerable<string> Values(JsonNode? node) => node switch
    {
        JsonObject members => members.SelectMany(member => Values(member.Value)),
        JsonArray items => items.SelectMany(Values),
        JsonValue value when value.GetValueKind() == JsonValueKind.String => [value.GetValue<string>()],
        _ => [],
    };

    /// <summary>Every name of a member, at any depth.</summary>
    private static IEnumerable<string> NamesIn(JsonNode? node) => node switch
    {
        JsonObject members => members.SelectMany(member => NamesIn(member.Value).Prepend(member.Key)),
        JsonArray items => items.SelectMany(NamesIn),
        _ => [],
    };

    private static void Add(JsonObject message, string name, JsonObject values)
    {
        if (values.Count > 0)
        {
            message[name] = values;
        }
    }

    private static string Unescaped(string text) => Uri.UnescapeDataString(text);

    [GeneratedRegex(@"\{([^}]*)\}", RegexOptions.CultureInvariant)]
    private static partial Regex PathParameter();
}
