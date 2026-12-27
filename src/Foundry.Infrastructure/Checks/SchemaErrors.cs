using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Json.Schema;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// One thing a document does wrong against a schema: the keyword that refused, where, and why; and the JSON pointer, in the
/// schema's text, of the schema that holds the keyword.
/// </summary>
internal sealed record SchemaError(string Keyword, string EvaluationPath, string InstanceLocation, string Message, string SchemaLocation = "")
{
    /// <summary>The name of the property a refusing <c>additionalProperties</c> is about: the last segment of its place.</summary>
    internal string Property() =>
        Unescaped(InstanceLocation[(InstanceLocation.LastIndexOf('/') + 1)..]);

    private static string Unescaped(string segment) => segment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
}

/// <summary>
/// The errors of a document against a JSON schema, read as a person would: a <c>oneOf</c> that no alternative matches is
/// explained by the alternative that comes closest (the fewest errors), not by every alternative. An example with an unknown
/// property thus reports that property, not the properties of a request/response pair a unidirectional message would not know.
/// </summary>
internal static partial class SchemaErrors
{
    private const string OneOf = "oneOf";

    /// <summary>The keywords whose error only says that something below them failed: the leaf below says what.</summary>
    private static readonly HashSet<string> Aggregates = new(StringComparer.Ordinal)
    {
        "properties", "patternProperties", "additionalProperties", "items", "prefixItems", "contains", "allOf", "anyOf",
        "dependentSchemas", "unevaluatedProperties", "unevaluatedItems", "propertyNames", "$ref", "not", "if", "then", "else",
    };

    /// <summary>
    /// The schema text read once, with the <c>$id</c> fragments of a draft-7 style dropped (the library refuses them), in a
    /// registry of its own: the library's shared one refuses a second schema of the same <c>$id</c> in the process.
    /// </summary>
    internal static JsonSchema Schema(string text) =>
        JsonSchema.FromText(WithoutFragmentIds(JsonNode.Parse(text)!).ToJsonString(), new BuildOptions { SchemaRegistry = new SchemaRegistry() });

    /// <summary>The errors kept for the document: the leaves, every failing <c>oneOf</c> replaced by its closest alternative.</summary>
    internal static IReadOnlyList<SchemaError> Explained(JsonSchema schema, JsonNode? document) => Explained(schema, document, false);

    /// <summary>The errors kept for the document, a <c>format</c> the library knows checked when <paramref name="formats"/>.</summary>
    internal static IReadOnlyList<SchemaError> Explained(JsonSchema schema, JsonNode? document, bool formats)
    {
        using var element = Read(document);
        var results = schema.Evaluate(element.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List, RequireFormatValidation = formats });
        if (results.IsValid)
        {
            return [];
        }

        var errors = (results.Details ?? [])
            .Where(detail => detail.Errors is not null)
            .SelectMany(detail => detail.Errors!.Select(error => new SchemaError(error.Key, detail.EvaluationPath.ToString(), detail.InstanceLocation.ToString(), error.Value, Uri.UnescapeDataString(detail.SchemaLocation?.Fragment.TrimStart('#') ?? string.Empty))))
            .ToList();
        var failing = errors.Where(error => error.Keyword == OneOf).OrderBy(error => error.EvaluationPath.Length).ToList();
        var kept = errors.Where(error => !Aggregates.Contains(error.Keyword) && error.Keyword != OneOf && !IsInAPassingAlternative(error, failing)).ToList();
        failing.ForEach(oneOf => kept = [.. kept.Except(FarAlternatives(oneOf, kept))]);
        return kept;
    }

    /// <summary>Whether the schema accepts the document, its formats checked: no error is written down, so that a wide schema holds no memory.</summary>
    internal static bool Accepts(JsonSchema schema, JsonNode? document)
    {
        using var element = Read(document);
        return schema.Evaluate(element.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.Flag, RequireFormatValidation = true }).IsValid;
    }

    private static JsonDocument Read(JsonNode? document) =>
        JsonDocument.Parse(document?.ToJsonString() ?? "null", new JsonDocumentOptions { MaxDepth = Foundry.Infrastructure.OpenApi.ReadingLimits.Depth + 8 });

    /// <summary>An error inside an alternative of a <c>oneOf</c> that no failing <c>oneOf</c> of that place reports: the alternative lost, another one matched.</summary>
    private static bool IsInAPassingAlternative(SchemaError error, List<SchemaError> failing) =>
        Alternatives().Matches(error.EvaluationPath).Any(alternative =>
            !failing.Any(oneOf => oneOf.EvaluationPath == error.EvaluationPath[..alternative.Index] && Within(error, oneOf.InstanceLocation)));

    private static List<SchemaError> FarAlternatives(SchemaError oneOf, List<SchemaError> errors)
    {
        var evaluation = oneOf.EvaluationPath + "/oneOf/";
        var byAlternative = errors
            .Where(error => error.EvaluationPath.StartsWith(evaluation, StringComparison.Ordinal) && Within(error, oneOf.InstanceLocation))
            .GroupBy(error => Alternative(error, evaluation))
            .Select(group => group.ToList())
            .ToList();
        if (byAlternative.Count == 0)
        {
            return [];
        }

        var closest = byAlternative.MinBy(group => group.Count)!;
        return [.. byAlternative.Where(group => !ReferenceEquals(group, closest)).SelectMany(group => group)];
    }

    private static bool Within(SchemaError error, string instance) =>
        instance.Length == 0 || error.InstanceLocation == instance || error.InstanceLocation.StartsWith(instance + "/", StringComparison.Ordinal);

    private static string Alternative(SchemaError error, string evaluation)
    {
        var rest = error.EvaluationPath[evaluation.Length..];
        var end = rest.IndexOf('/', StringComparison.Ordinal);
        return end < 0 ? rest : rest[..end];
    }

    [GeneratedRegex(@"/oneOf/\d+")]
    private static partial Regex Alternatives();

    private static JsonNode WithoutFragmentIds(JsonNode node)
    {
        if (node is JsonObject members)
        {
            members.Where(member => member.Key == "$id" && member.Value is JsonValue value && value.ToString().Contains('#', StringComparison.Ordinal)).ToList()
                .ForEach(member => members.Remove(member.Key));
            members.Select(member => member.Value).OfType<JsonNode>().ToList().ForEach(child => WithoutFragmentIds(child));
        }

        if (node is JsonArray items)
        {
            items.OfType<JsonNode>().ToList().ForEach(child => WithoutFragmentIds(child));
        }

        return node;
    }
}
