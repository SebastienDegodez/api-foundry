using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Yaml;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The examples of a mock (FR-604, FR-602), read against the contract written for it and against the masks of the very place each
/// body is of: the response its status takes, exact, by its hundred or by default. A parameter, a header or a field of a body
/// the contract does not declare is not copied, nor what is masked, by its path, wherever the example wrote it
/// (<see cref="PartnerMockBody"/>); a body no schema describes is left out, and one that is not the JSON the contract says withholds
/// its example: what it holds beside the contract cannot be told. An example one of whose texts, its name included,
/// still names what a partner may not read is withheld whole, the names of the parameters and of the fields the contract
/// declares excepted, which it tells anyway: no part of it could be cut without telling that something was. So is an example
/// where a masked field cannot be told from the rest, a body that is not JSON among them.
/// </summary>
internal sealed partial class PartnerMockExamples(PartnerMockSchemas schemas)
{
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
        var (place, content) = operation.ResponseTaken(answer.Status);
        if (!Body(HiddenFields.At("body", operation.Operation.Masks), example.Body, operation.RequestContent, request, free)
            || !Body(HiddenFields.At(place, operation.Operation.Masks), answer.Body, content, response, free))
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
    private bool Body(HiddenFields hidden, string text, JsonObject? content, JsonObject message, List<string> free)
    {
        if (text.Length == 0 || content is null || content.Count == 0)
        {
            return true;
        }

        var json = Parsed(text);
        var declared = content.FirstOrDefault(media => media.Key.Contains("json", StringComparison.OrdinalIgnoreCase));
        if (json is null && (declared.Key is not null || hidden.Any()))
        {
            return false;
        }

        var (type, media) = declared.Key is null ? content.GetAt(0) : declared;
        if (media?["schema"] is not { } schema)
        {
            return true;
        }

        var body = new PartnerMockBody(schemas, hidden);
        var kept = json is null ? JsonValue.Create(text) : body.Kept(json, schema);
        if (message.ContainsKey("status"))
        {
            message["mediaType"] = type;
        }

        message["body"] = kept;
        free.AddRange(body.Free);
        return !body.Undecided;
    }

    /// <summary>The body as JSON; none when it is not, or when an object of it says a member twice, of which one alone would be read.</summary>
    private static JsonNode? Parsed(string text)
    {
        try
        {
            return JsonNode.Parse(text, documentOptions: JsonAsYaml.Reading with { AllowDuplicateProperties = false });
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
