using System.Globalization;
using System.Text.Json.Nodes;
using Json.Schema;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// A schema of the contract as a JSON Schema 2020-12 document, and what it refuses in a value (E5.5). Microsoft.OpenApi writes
/// the schema as OpenAPI 3.1 does, whatever the contract's version: a 3.0 <c>nullable</c> is a <c>null</c> type more, a 3.0
/// boolean <c>exclusiveMinimum</c> its bound. The schemas of the contract's components the root refers to, directly or not, come
/// along as <c>$defs</c>, every <c>#/components/schemas/</c> reference pointing there, so a schema that contains itself stays a reference; the root's own
/// <c>$defs</c> join them. Any other pointer inside the contract (<c>#/paths/~1pastry/…/schema</c>, a <c>$defs</c> the library
/// writes from the place of its schema) is followed in the contract as the library writes it, its target copied into
/// <c>$defs</c> under a name of its own. Only the
/// annotations of a schema and its extensions are taken off, never the values of <c>enum</c>, <c>const</c> or
/// <c>default</c>, nor a property named like an annotation. A <c>oneOf</c> no alternative matches is explained by its closest
/// one (<see cref="SchemaErrors"/>); a <c>format</c> the validator knows is checked.
/// </summary>
internal sealed class ContractSchema
{
    private const string Draft202012 = "https://json-schema.org/draft/2020-12/schema";
    private const string Components = "#/components/schemas/";
    private const string Definitions = "$defs";

    private static readonly HashSet<string> Annotations = new(StringComparer.Ordinal)
    {
        "example", "examples", "description", "title", "xml", "externalDocs", "discriminator", "readOnly", "writeOnly",
        "deprecated", "nullable", "$schema", "$id", "$comment",
    };

    private static readonly HashSet<string> SchemaMaps = new(StringComparer.Ordinal) { "properties", "patternProperties", "definitions", Definitions, "dependentSchemas" };

    private static readonly HashSet<string> SchemaLists = new(StringComparer.Ordinal) { "allOf", "anyOf", "oneOf", "prefixItems" };

    private static readonly HashSet<string> Schemas = new(StringComparer.Ordinal)
    {
        "items", "additionalProperties", "not", "if", "then", "else", "contains", "propertyNames", "unevaluatedProperties",
        "unevaluatedItems", "additionalItems",
    };

    private const string LocalName = "local-";

    private readonly JsonObject tree;
    private readonly int levels;
    private readonly JsonSchema schema;

    /// <summary>Where the root is in the tree, when the roots of a contract are built together: its group, then its place there; none for a root of its own.</summary>
    private readonly (string Group, string Place)? part;

    private ContractSchema(JsonObject tree, Action<long>? charge = null)
    {
        this.tree = tree;
        var text = tree.ToJsonString();
        charge?.Invoke(text.Length);
        levels = DeepStack.Levels(tree);
        schema = DeepStack.For(levels, () => SchemaErrors.Schema(text));
    }

    private ContractSchema(ContractSchema whole, (string Group, string Place) part)
    {
        (tree, levels, schema) = (whole.tree, whole.levels, whole.schema);
        this.part = part;
    }

    /// <summary>The schemas of many roots of a contract, in their order, built once with what they refer to, which each of them alone would build again.</summary>
    internal static IReadOnlyList<ContractSchema> Of(JsonObject document, IReadOnlyList<IOpenApiSchema> roots)
    {
        // In groups: the validator goes through every property an object declares, the ones the value lacks included.
        var groups = roots.Chunk((int)Math.Ceiling(Math.Sqrt(roots.Count)) + 1).ToList();
        var whole = new ContractSchema(new Bundle(document, null, false).Tree(Holding(groups.Select(group => (JsonNode?)Holding(group.Select(Json))))));
        return [.. groups.SelectMany((group, rank) => group.Select((_, place) => new ContractSchema(whole, (Name(rank), Name(place)))))];
    }

    private static JsonObject Holding(IEnumerable<JsonNode?> parts) => new() { ["properties"] = new JsonObject(parts.Select((part, rank) => KeyValuePair.Create(Name(rank), part))) };

    private static string Name(int rank) => rank.ToString(CultureInfo.InvariantCulture);

    /// <summary>The root's schema, with the schemas of the contract (<paramref name="document"/>, as the library writes it) it may refer to.</summary>
    internal static ContractSchema Of(JsonObject document, IOpenApiSchema root) => Of(document, root, null);

    /// <summary>
    /// The same schema for one direction of a call: a field <paramref name="withheld"/> there (<c>readOnly</c> in a request,
    /// <c>writeOnly</c> in a response) is no longer required, as OpenAPI says.
    /// </summary>
    internal static ContractSchema Of(JsonObject document, IOpenApiSchema root, string? withheld) => new(new Bundle(document, withheld, false).Tree(Json(root)));

    /// <summary>A schema the contract (<paramref name="document"/>) writes as JSON Schema itself, as AsyncAPI does, with those it may refer to; what an older dialect writes otherwise is read as it means.</summary>
    /// <remarks><paramref name="charge"/> is told the characters to build, those it refers to included, before they are.</remarks>
    internal static ContractSchema Of(JsonObject document, JsonNode root, Action<long> charge) => new(new Bundle(document, null, true, charge).Tree(root.DeepClone()), charge);

    /// <summary>The contract as the library writes it in OpenAPI 3.1: what a pointer of a schema points into.</summary>
    internal static JsonObject Document(OpenApiDocument api)
    {
        using var text = new StringWriter(CultureInfo.InvariantCulture);
        api.SerializeAsV31(new OpenApiJsonWriter(text));
        return JsonNode.Parse(text.ToString()) as JsonObject ?? [];
    }

    /// <summary>What the schema refuses in that value.</summary>
    internal IReadOnlyList<SchemaError> Violations(JsonNode? value)
    {
        if (part is not var (group, place))
        {
            return DeepStack.For(levels, () => SchemaErrors.Explained(schema, value, true));
        }

        var held = new JsonObject { [group] = new JsonObject { [place] = value?.DeepClone() } };
        return [.. DeepStack.For(levels, () => SchemaErrors.Explained(schema, held, true))
            .Select(error => error with { InstanceLocation = error.InstanceLocation[(group.Length + place.Length + 2)..] })];
    }

    /// <summary>Whether the schema accepts that value, without what it refuses in it.</summary>
    internal bool Accepts(JsonNode? value) => SchemaErrors.Accepts(schema, value);

    /// <summary>The evaluations <see cref="Accepts"/> asks for that value, counted up to <paramref name="most"/> (<see cref="EvaluationWork"/>).</summary>
    internal long WorkOn(JsonNode? value, long most) => new EvaluationWork(tree, most).Of(value);

    /// <summary>
    /// What the schema allows where an error points (<c>S, M, L</c> for an <c>enum</c>, <c>number</c> for a <c>type</c>,
    /// <c>0.01</c> for a <c>minimum</c>): the keyword's value, its list joined.
    /// </summary>
    internal string Allowed(SchemaError error)
    {
        lock (tree)
        {
            return Text(Keyword(error));
        }
    }

    /// <summary>The names a refusing <c>required</c> asks for and the object at its place lacks.</summary>
    internal IReadOnlyList<string> Missing(SchemaError error, JsonNode? document)
    {
        var instance = ValuePlace.Steps(error.InstanceLocation).Aggregate(document, Step) as JsonObject;
        lock (tree)
        {
            return Keyword(error) is JsonArray names
                ? [.. names.Select(name => name?.ToString() ?? string.Empty).Where(name => instance is null || !instance.ContainsKey(name))]
                : [];
        }
    }

    /// <summary>
    /// The value of the refusing keyword in the schema that holds it: the deepest schema along the error's schema location
    /// that has the keyword (the validator may append a step past it, as it does under <c>items</c>).
    /// </summary>
    private JsonNode? Keyword(SchemaError error)
    {
        var steps = ValuePlace.Steps(error.SchemaLocation);
        var path = new List<JsonNode?> { tree };
        foreach (var step in steps)
        {
            path.Add(Step(path[^1], step));
        }

        return path.AsEnumerable().Reverse().OfType<JsonObject>().FirstOrDefault(schema => schema.ContainsKey(error.Keyword))?[error.Keyword];
    }

    internal static JsonNode? Step(JsonNode? node, string step) => node switch
    {
        JsonObject members => members[step],
        JsonArray items when int.TryParse(step, NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index < items.Count => items[index],
        _ => null,
    };

    private static string Text(JsonNode? node) => node switch
    {
        null => string.Empty,
        JsonArray items => string.Join(", ", items.Select(item => item is null ? "null" : Text(item))),
        JsonValue value when value.TryGetValue<decimal>(out var number) => number.ToString("G29", CultureInfo.InvariantCulture),
        JsonValue value => value.ToString(),
        _ => node.ToJsonString(),
    };

    private static JsonNode? Json(IOpenApiSchema schema)
    {
        using var text = new StringWriter(CultureInfo.InvariantCulture);
        schema.SerializeAsV31(new OpenApiJsonWriter(text));
        return JsonNode.Parse(text.ToString());
    }

    /// <summary>
    /// The <c>$defs</c> of one root's schema: the components of the contract it reaches, the root's own definitions, and the target of
    /// every other pointer inside the contract, each copied once under a name of its own (a target that contains itself
    /// stays a reference). Takes the annotations and extensions off every schema it holds.
    /// </summary>
    private sealed class Bundle(JsonObject document, string? withheld, bool olderDialects, Action<long>? charge = null)
    {
        private readonly JsonObject definitions = [];
        private readonly Dictionary<JsonNode, string> named = new(ReferenceEqualityComparer.Instance);
        private readonly Queue<(string Name, JsonNode Target)> copied = new();
        private readonly JsonObject components = document["components"]?["schemas"] as JsonObject ?? [];
        private readonly HashSet<string> reached = new(StringComparer.Ordinal);
        private readonly Queue<string> awaited = new();
        private long nodes;
        private int names;

        internal JsonObject Tree(JsonNode? root)
        {
            var tree = root as JsonObject ?? [];
            var own = tree[Definitions] as JsonObject;
            tree.Remove(Definitions);
            var kept = (own ?? []).Where(definition => !components.ContainsKey(definition.Key)).ToList();

            // Every name first: a copy made while one is cleaned takes the name of none of them.
            foreach (var definition in kept)
            {
                definitions[definition.Key] = null;
            }

            foreach (var definition in kept)
            {
                definitions[definition.Key] = Cleaned(definition.Value?.DeepClone());
            }

            Cleaned(tree);
            while (awaited.Count + copied.Count > 0)
            {
                var (name, target) = copied.TryDequeue(out var local) ? local : (awaited.Peek(), components[awaited.Dequeue()]);
                Copy(name, target);
            }

            tree[Definitions] = definitions;
            tree["$schema"] = Draft202012;
            return tree;
        }

        /// <summary>
        /// Copies a schema among the definitions, in its turn and never inside another copy, however long the chain of references.
        /// The pointers may name a part and each of those it holds: what they copy together is bounded, as the parts of a contract are.
        /// </summary>
        private void Copy(string name, JsonNode? target)
        {
            nodes += DeepStack.Nodes(target);
            if (nodes > OpenApi.ReadingLimits.ExpandedNodes)
            {
                charge?.Invoke(nodes);
                throw new JsonSchemaException("The references of this schema copy too much of the contract.");
            }

            definitions[name] = Cleaned(target?.DeepClone());
        }

        /// <summary>Takes the annotations and extensions off a schema and off every schema it holds; points its references at <c>$defs</c>.</summary>
        private JsonNode? Cleaned(JsonNode? node)
        {
            if (node is not JsonObject members)
            {
                return node;
            }

            Withhold(members);
            if (olderDialects)
            {
                OlderDialects.Translate(members);
            }

            foreach (var name in members.Select(member => member.Key).Where(name => Annotations.Contains(name) || name.StartsWith("x-", StringComparison.Ordinal)).ToList())
            {
                members.Remove(name);
            }

            if (members["$ref"] is JsonValue reference && reference.TryGetValue<string>(out var target) && Pointed(target) is { } pointed)
            {
                members["$ref"] = pointed;
            }

            foreach (var member in members.ToList())
            {
                Held(member.Key, member.Value);
            }

            return members;
        }

        /// <summary>
        /// Where a reference points among the <c>$defs</c>: a component by its name, any other pointer inside the contract by
        /// the name of the copy of its target; <see langword="null"/> when it is left as it is (a <c>$defs</c> of the root,
        /// the document itself, a pointer to nothing: the validator refuses that one).
        /// </summary>
        private string? Pointed(string target)
        {
            // A pointer inside a component may go through what an older dialect writes otherwise: its target is copied as any other.
            if (target.StartsWith(Components, StringComparison.Ordinal) && !(olderDialects && target.IndexOf('/', Components.Length) >= 0))
            {
                Reach(target);
                return "#/" + Definitions + "/" + target[Components.Length..];
            }

            if (target.StartsWith("#/" + Definitions + "/", StringComparison.Ordinal))
            {
                Reach(Components + target[(Definitions.Length + 3)..]);
                return null;
            }

            if (!target.StartsWith("#/", StringComparison.Ordinal))
            {
                return null;
            }

            if (Target(target) is not { } found)
            {
                return null;
            }

            // Named by what it points to: a pointer may be spelt in many ways.
            if (!named.TryGetValue(found, out var name))
            {
                name = FreeName();
                named[found] = name;
                copied.Enqueue((name, found));
            }

            return "#/" + Definitions + "/" + name;
        }

        /// <summary>A name neither a component nor a definition of the root has.</summary>
        private string FreeName()
        {
            string name;
            do
            {
                name = LocalName + (++names).ToString(CultureInfo.InvariantCulture);
            }
            while (components.ContainsKey(name) || definitions.ContainsKey(name));
            return name;
        }

        /// <summary>The component a pointer names, or goes through, is copied in its turn, once: never inside this copy, however long the chain of references.</summary>
        private void Reach(string pointer)
        {
            if (Component(pointer) is { } name && components.ContainsKey(name) && reached.Add(name))
            {
                awaited.Enqueue(name);
            }
        }

        private static string? Component(string pointer) => ValuePlace.Steps(Uri.UnescapeDataString(pointer[1..])).Skip(2).FirstOrDefault();

        /// <summary>Takes out of <c>required</c> the fields withheld in this direction, whether the field says it or the component it refers to.</summary>
        private void Withhold(JsonObject schema)
        {
            if (withheld is null || schema["required"] is not JsonArray required || schema["properties"] is not JsonObject fields)
            {
                return;
            }

            foreach (var name in required.Where(name => IsWithheld(fields[name?.ToString() ?? string.Empty])).ToList())
            {
                required.Remove(name);
            }
        }

        private bool IsWithheld(JsonNode? field) =>
            Says(field) || (field is JsonObject reference && reference["$ref"]?.ToString() is { } target && target.StartsWith(Components, StringComparison.Ordinal)
                && Component(target) is { } name && Says(components[name]));

        private bool Says(JsonNode? field) => field is JsonObject members && members[withheld!] is JsonValue value && value.TryGetValue<bool>(out var said) && said;

        /// <summary>
        /// The node a pointer names in the contract. The library writes a pointer into a path item with its first step twice
        /// (<c>#/paths/paths/~1pastry…</c>): read without it when it names nothing as written.
        /// </summary>
        private JsonNode? Target(string pointer)
        {
            var steps = ValuePlace.Steps(Uri.UnescapeDataString(pointer[1..]));
            return At(steps) ?? (steps.Count > 1 && steps[0] == steps[1] ? At(steps.Skip(1)) : null);
        }

        private JsonNode? At(IEnumerable<string> steps) => steps.Aggregate((JsonNode?)document, Step);

        private void Held(string keyword, JsonNode? value)
        {
            if (SchemaMaps.Contains(keyword) && value is JsonObject map)
            {
                map.Select(member => member.Value).ToList().ForEach(child => Cleaned(child));
            }

            if ((SchemaLists.Contains(keyword) || Schemas.Contains(keyword)) && value is JsonArray list)
            {
                list.ToList().ForEach(child => Cleaned(child));
            }

            if (Schemas.Contains(keyword) && value is JsonObject single)
            {
                Cleaned(single);
            }
        }
    }
}

/// <summary>
/// The schemas of one contract (E5.5), each root's built once and kept with the contract: a keystroke checks its value
/// against a schema already built. The contract is written as the library writes it once, when a first schema is built.
/// With <paramref name="together"/>, the roots of its bodies are built at once, for one who checks them all: a schema of hundreds
/// of operations over the same types costs as much as one of them.
/// </summary>
internal sealed class ContractSchemas(OpenApiDocument api, bool together = false)
{
    private readonly Dictionary<IOpenApiSchema, ContractSchema> built = new(ReferenceEqualityComparer.Instance);
    private readonly Lock gate = new();
    private JsonObject? document;
    private bool awaited = together;

    /// <summary>The schema of that root, built on its first use.</summary>
    internal ContractSchema Of(IOpenApiSchema root)
    {
        lock (gate)
        {
            document ??= ContractSchema.Document(api);
            if (awaited)
            {
                awaited = false;
                BuildTogether(document);
            }

            if (!built.TryGetValue(root, out var schema))
            {
                schema = ContractSchema.Of(document, root);
                built[root] = schema;
            }

            return schema;
        }
    }

    /// <summary>A rule the validator cannot read (a <c>pattern</c>) would refuse them all: each root is then built on its own.</summary>
    private void BuildTogether(JsonObject contract)
    {
        var roots = ValueSchema.Bodies(api);
        try
        {
            foreach (var (root, schema) in roots.Zip(ContractSchema.Of(contract, roots)))
            {
                built[root] = schema;
            }
        }
        catch (Exception unreadable) when (unreadable is RefResolutionException or JsonSchemaException or ArgumentException)
        {
            // Nothing is kept: the roots are built one by one.
        }
    }
}
