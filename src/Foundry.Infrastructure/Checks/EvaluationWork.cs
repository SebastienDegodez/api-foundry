using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The most schemas the validator evaluates to judge one value: two alternatives that refer to the same next one, twenty times over,
/// are a million evaluations in two kilobytes of text. Counted without evaluating anything, each schema met once per place of the
/// value however many ways lead to it, and never beyond <paramref name="most"/>: a contract is hostile input (§11 Isolation).
/// What cannot be followed (an anchor, a reference that comes back to itself on the same value, a chain too long for the stack)
/// counts as too much.
/// </summary>
internal sealed class EvaluationWork(JsonObject tree, long most)
{
    /// <summary>The schemas applied one inside another that are followed: far more than a model nests, far fewer than the stack holds.</summary>
    private const int Depth = 500;

    /// <summary>How many comparisons of values weigh as much as the evaluation of a schema.</summary>
    private const int ComparisonsPerSchema = 100;

    private static readonly string[] SameValueLists = ["allOf", "anyOf", "oneOf"];

    private static readonly string[] SameValue = ["not", "if", "then", "else"];

    private static readonly string[] References = ["$ref", "$dynamicRef", "$recursiveRef"];

    private static readonly string[] EveryMember = ["additionalProperties", "unevaluatedProperties", "propertyNames"];

    private static readonly string[] EveryItem = ["items", "contains", "unevaluatedItems"];

    /// <summary>Stands for a null of the value, which has no node of its own.</summary>
    private static readonly JsonNode Null = JsonValue.Create("null");

    private readonly Dictionary<(JsonNode Schema, JsonNode Value), long?> counted = new(Pairs.Instance);
    private long steps;

    /// <summary>The evaluations this value asks for; <c>most + 1</c> when it is more than the most allowed.</summary>
    internal long Of(JsonNode? value) => Of(tree, value ?? Null, 0);

    private long Of(JsonNode? schema, JsonNode value, int depth)
    {
        if (++steps > most || depth > Depth)
        {
            return most + 1;
        }

        if (schema is not JsonObject members)
        {
            return 1;
        }

        if (counted.TryGetValue((schema, value), out var known))
        {
            return known ?? most + 1;
        }

        counted[(schema, value)] = null;
        var total = 1 + Comparisons(members, value);
        foreach (var (applied, target) in Applied(members, value))
        {
            total += Of(applied, target, depth + 1);
            if (total > most)
            {
                return most + 1;
            }
        }

        counted[(schema, value)] = total;
        return total;
    }

    private long Comparisons(JsonObject schema, JsonNode value)
    {
        var listed = (schema["enum"] as JsonArray)?.Count ?? 0;
        long items = schema.ContainsKey("uniqueItems") && value is JsonArray list ? list.Count : 0;
        return Math.Min(most, (listed + (items * items)) / ComparisonsPerSchema);
    }

    private IEnumerable<(JsonNode? Schema, JsonNode Value)> Applied(JsonObject schema, JsonNode value) =>
        Referred(schema).Concat(Alternatives(schema)).Select(applied => (applied, value))
            .Concat(value switch
            {
                JsonObject fields => OnFields(schema, fields),
                JsonArray items => OnItems(schema, items),
                _ => [],
            });

    private IEnumerable<JsonNode?> Referred(JsonObject schema) =>
        References.Where(schema.ContainsKey).Select(keyword => Target(schema[keyword]?.ToString() ?? string.Empty) ?? Unfollowed(schema));

    /// <summary>A schema already being counted on this value: what counts as too much.</summary>
    private static JsonObject Unfollowed(JsonObject schema) => schema;

    private JsonNode? Target(string reference) => reference switch
    {
        "#" => tree,
        _ when reference.StartsWith("#/", StringComparison.Ordinal) =>
            ValuePlace.Steps(Uri.UnescapeDataString(reference[1..])).Aggregate((JsonNode?)tree, ContractSchema.Step),
        _ => null,
    };

    private static IEnumerable<JsonNode?> Alternatives(JsonObject schema) =>
        SameValueLists.SelectMany(keyword => schema[keyword] as JsonArray ?? [])
            .Concat(SameValue.Where(schema.ContainsKey).Select(keyword => schema[keyword]))
            .Concat((schema["dependentSchemas"] as JsonObject ?? []).Select(dependent => dependent.Value));

    private static IEnumerable<(JsonNode?, JsonNode)> OnFields(JsonObject schema, JsonObject fields)
    {
        var properties = schema["properties"] as JsonObject ?? [];
        var every = (schema["patternProperties"] as JsonObject ?? []).Select(pattern => pattern.Value)
            .Concat(EveryMember.Where(schema.ContainsKey).Select(keyword => schema[keyword])).ToList();
        return fields.SelectMany(field => every
            .Concat(properties.TryGetPropertyValue(field.Key, out var own) ? [own] : [])
            .Select(applied => (applied, field.Value ?? Null)));
    }

    private static IEnumerable<(JsonNode?, JsonNode)> OnItems(JsonObject schema, JsonArray items)
    {
        var first = schema["prefixItems"] as JsonArray ?? [];
        var every = EveryItem.Where(schema.ContainsKey).Select(keyword => schema[keyword]).ToList();
        return items.SelectMany((item, index) => every
            .Concat(index < first.Count ? [first[index]] : [])
            .Select(applied => (applied, item ?? Null)));
    }

    /// <summary>A schema and a value by their nodes, never by what they hold.</summary>
    private sealed class Pairs : IEqualityComparer<(JsonNode Schema, JsonNode Value)>
    {
        internal static readonly Pairs Instance = new();

        public bool Equals((JsonNode Schema, JsonNode Value) x, (JsonNode Schema, JsonNode Value) y) =>
            ReferenceEquals(x.Schema, y.Schema) && ReferenceEquals(x.Value, y.Value);

        public int GetHashCode((JsonNode Schema, JsonNode Value) pair) =>
            HashCode.Combine(RuntimeHelpers.GetHashCode(pair.Schema), RuntimeHelpers.GetHashCode(pair.Value));
    }
}
