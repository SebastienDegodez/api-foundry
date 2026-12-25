using System.Text.Json.Nodes;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// One JSON body of an example, read against the schemas written for the mock and against the fields hidden at its place
/// (FR-604, FR-602): only what a schema declares is kept, and a hidden field never is, by its path, whatever the schema leaves
/// open around it. Where a hidden field cannot be told from the rest, its value is not of the shape the contract says, or a
/// member no schema describes bears its name, the body is <see cref="Undecided"/>, and the example is withheld.
/// </summary>
internal sealed class PartnerMockBody(PartnerMockSchemas schemas, HiddenFields hidden)
{
    private const int DepthLimit = 64;

    private readonly List<string> free = [];

    /// <summary>The names of the members kept that no schema describes, which may tell what a partner may not read.</summary>
    internal IReadOnlyList<string> Free => free;

    internal bool Undecided { get; private set; }

    /// <summary>What this schema declares of this body, but what is hidden.</summary>
    internal JsonNode? Kept(JsonNode body, JsonNode schema) => Kept(body, Alternatives(schema), string.Empty, 0);

    private JsonNode? Kept(JsonNode? value, IReadOnlyList<JsonNode> declared, string path, int depth)
    {
        Undecided |= value is not null && ((value is not JsonObject && hidden.AreInTheObject(path)) || (value is not JsonArray && hidden.AreInTheItems(path)));
        if (depth > DepthLimit)
        {
            return null;
        }

        return value switch
        {
            JsonArray items => ItemsOf(items, Under(declared, "items"), path + "[]", depth + 1),
            JsonObject members => MembersOf(members, declared, path, depth + 1),
            _ => value?.DeepClone(),
        };
    }

    private JsonArray ItemsOf(JsonArray items, IReadOnlyList<JsonNode> declared, string path, int depth) =>
        hidden.Hold(path) ? [] : new JsonArray([.. items.Select(item => Kept(item, declared, path, depth))]);

    private JsonObject MembersOf(JsonObject members, IReadOnlyList<JsonNode> declared, string path, int depth)
    {
        var kept = new JsonObject();
        foreach (var (name, member) in members)
        {
            var under = path.Length == 0 ? name : path + "." + name;
            if (!hidden.Hold(under) && SchemasOf(name, declared) is { Count: > 0 } schemasOf)
            {
                kept[name] = Kept(member, schemasOf, under, depth);
            }
        }

        return kept;
    }

    /// <summary>The schemas of a member: those that declare it, else those the contract gives any other one; none when it takes none.</summary>
    private List<JsonNode> SchemasOf(string name, IReadOnlyList<JsonNode> declared)
    {
        var own = declared.Select(schema => (schema as JsonObject)?["properties"]?[name]).OfType<JsonNode>().ToList();
        if (own.Count > 0)
        {
            return [.. own.SelectMany(Alternatives)];
        }

        var others = Under(declared, "additionalProperties");
        if (others.Count > 0)
        {
            free.Add(name);
            Undecided |= hidden.Bear(name);
        }

        return others;
    }

    /// <summary>What these schemas declare under this keyword; a schema that is « true » declares whatever is there.</summary>
    private List<JsonNode> Under(IReadOnlyList<JsonNode> declared, string keyword) =>
        [.. declared.Select(schema => schema is JsonObject holder ? holder[keyword] : schema).OfType<JsonNode>().SelectMany(Alternatives)];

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
            foreach (var member in PartnerMockSchemas.Combinations)
            {
                ((followed as JsonObject)?[member] as JsonArray)?.OfType<JsonNode>().ToList().ForEach(pending.Push);
            }
        }

        return found;
    }
}
