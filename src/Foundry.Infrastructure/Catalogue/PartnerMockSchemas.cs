using System.Text.Json.Nodes;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The schemas of the contract of a mock (FR-604, FR-602), written by a white list of the keywords that say a shape: a keyword
/// not listed, a description or a default value among them, is not copied, and a list of values or a pattern that names what a
/// partner may not read is left out, and so is a field whose name tells a name kept inside the company. A schema nothing is hidden of stays a component, under its name
/// or, when that one is withheld (<see cref="PartnerMockTypeNames"/>), once for each operation or schema that uses it, under the
/// name of its first place there, so that none renames the type of another, or once for all under that of its first place in the
/// contract (<paramref name="once"/>), when the former would be too large; one
/// an operation hides a field of is written in place, for that operation alone, without the field nor anything under it, by the
/// very paths the masks are put on (<c>customer.email</c>, <c>lines[].sku</c>). There, a schema that holds itself is left open
/// without a field: no mask can be put on what is deeper. So is a reference to a file or to an address.
/// </summary>
internal sealed class PartnerMockSchemas(ContractNode root, Func<string, bool> tells, Func<string, bool> isInternal, PartnerMockTypeNames names, bool once)
{
    private const string PlainJson = "application/json";

    internal const string Kind = "schemas";
    private const string Reference = "$ref";

    /// <summary>The schemas written again for another place, all told, before each is written once.</summary>
    private const int SchemasWrittenAgain = 10_000;

    /// <summary>The path a place is named by: the rest would be cut from its name.</summary>
    private const int LongestPath = 200;

    private static readonly string[] Numbers =
        ["minimum", "maximum", "multipleOf", "minLength", "maxLength", "minItems", "maxItems", "minProperties", "maxProperties", "exclusiveMinimum", "exclusiveMaximum"];

    private static readonly string[] Switches = ["nullable", "uniqueItems", "readOnly", "writeOnly", "deprecated"];
    private static readonly string[] Texts = ["format", "pattern"];
    internal static readonly string[] Combinations = ["allOf", "anyOf", "oneOf"];
    private static readonly string[] Kinds = ["string", "number", "integer", "boolean", "array", "object", "null"];

    private readonly Dictionary<(string? Holder, string Name), string> named = [];
    private readonly Queue<Awaited> awaiting = new();
    private readonly HashSet<string> received = new(StringComparer.Ordinal);
    private readonly HashSet<string> fields = new(StringComparer.Ordinal);
    private readonly HashSet<string> placed = new(StringComparer.Ordinal);
    private readonly List<ContractNode> masked = [];
    private readonly PartnerMockPlaceNames places = new();
    private readonly JsonObject components = [];
    private int written;
    private int again;

    /// <summary>The schemas of the contract written until now, by the name it gives them, as a component or in place.</summary>
    internal IReadOnlyCollection<string> Received => received;

    /// <summary>The names of the fields written until now.</summary>
    internal IReadOnlyCollection<string> Fields => fields;

    /// <summary>The parts a mask left out until now.</summary>
    internal IReadOnlyCollection<ContractNode> Masked => masked;

    /// <summary>The names of the schemas of this contract.</summary>
    internal PartnerMockTypeNames Names => names;

    /// <summary>Leaves out this part, which a mask hides.</summary>
    internal void Hide(ContractNode part) => masked.Add(part);

    /// <summary>This schema without the fields these masks hide at this place of their operation; <paramref name="holder"/> tells the operation and the place in words.</summary>
    internal JsonNode Written(ContractNode? declared, PartnerMasks masks, string place, string holder) =>
        Written(declared, new Spot(masks.Any(mask => mask.Part is MaskedField field && field.Field.Place == place) ? masks : null, place, string.Empty, [], holder), 0);

    /// <summary>
    /// What the mock calls this media type: itself, or plain JSON when it is JSON whose name tells a name kept inside the company
    /// (<c>application/vnd.payments-team+json</c>); none for any other that does.
    /// </summary>
    internal string? NameOf(string media)
    {
        if (!isInternal(media))
        {
            return media;
        }

        return media.Contains("json", StringComparison.OrdinalIgnoreCase) ? PlainJson : null;
    }

    /// <summary>Every component the schemas written refer to, and those these refer to in turn.</summary>
    internal JsonObject Components()
    {
        while (awaiting.TryDequeue(out var next))
        {
            var before = written;
            components[next.Component] = Written(next.Schema, next.Spot, next.Depth);
            again += next.IsAgain ? written - before : 0;
            if (again > SchemasWrittenAgain)
            {
                throw new PartnerMockTooLargeException();
            }
        }

        return components;
    }

    /// <summary>The schema this one refers to among those written, or itself.</summary>
    internal JsonNode? Followed(JsonNode? schema)
    {
        var followed = schema;
        var links = 0;
        while (followed is JsonObject holder && holder[Reference] is { } reference)
        {
            followed = links < ReadingLimits.NestedReferences * 3 ? components[reference.GetValue<string>()[("#/components/" + Kind + "/").Length..]] : null;
            links++;
        }

        return followed;
    }

    private JsonNode Written(ContractNode? declared, Spot spot, int depth)
    {
        if (++written > ReadingLimits.MappedSchemas || depth > ReadingLimits.ReferenceDepth)
        {
            throw new PartnerMockTooLargeException();
        }

        if (declared?.Scalar() is "true" or "false")
        {
            return JsonValue.Create(declared.Scalar() == "true");
        }

        if (declared?.Text(Reference) is not { } reference)
        {
            return declared is { IsMapping: true } ? Shape(declared, spot, depth) : new JsonObject();
        }

        var name = ContractNode.NameOf(reference, Kind);
        if (name is null || root.Child("components")?.Child(Kind)?.Child(name) is not { } target)
        {
            return new JsonObject();
        }

        received.Add(name);
        if (spot.Masks is null)
        {
            return new JsonObject { [Reference] = "#/components/" + Kind + "/" + ComponentOf(name, target, spot, depth) };
        }

        return spot.Following.Contains(name) ? new JsonObject() : Written(target, spot with { Following = [.. spot.Following, name] }, depth + 1);
    }

    /// <summary>The component of this schema: one for all, under its own name or that of its first place, or one for each holder.</summary>
    private string ComponentOf(string name, ContractNode target, Spot spot, int depth)
    {
        var withheld = names.Withholds(name);
        var key = (withheld && !once ? spot.Holder : null, name);
        if (!named.TryGetValue(key, out var component))
        {
            component = withheld ? places.Of(spot.Holder, spot.Path) : name;
            named[key] = component;
            var held = withheld ? spot with { Path = spot.Path[..Math.Min(spot.Path.Length, LongestPath)] } : new Spot(null, string.Empty, string.Empty, [], name);
            awaiting.Enqueue(new Awaited(component, target, held, withheld && !once ? depth + 1 : 0, withheld && !placed.Add(name)));
        }

        return component;
    }

    private JsonObject Shape(ContractNode schema, Spot spot, int depth)
    {
        var shape = new JsonObject();
        Set(shape, "type", TypeOf(schema.Child("type")));
        foreach (var keyword in Texts)
        {
            Set(shape, keyword, schema.Text(keyword) is { } text && !tells(text) ? JsonValue.Create(text) : null);
        }

        foreach (var keyword in Numbers.Concat(Switches))
        {
            Set(shape, keyword, schema.Child(keyword)?.Json() is JsonValue value && value.GetValueKind() is not System.Text.Json.JsonValueKind.String ? value : null);
        }

        Set(shape, "enum", ValuesOf(schema.Child("enum")));
        Set(shape, "const", schema.Child("const") is { } constant && Untold(constant) ? constant.Json() : null);
        Set(shape, "properties", PropertiesOf(schema.Child("properties"), spot, depth));
        Set(shape, "required", RequiredOf(schema.Child("required"), shape["properties"] as JsonObject, spot));
        Set(shape, "items", schema.Child("items") is { } items ? Written(items, spot with { Path = spot.Path + "[]" }, depth + 1) : null);
        Set(shape, "additionalProperties", schema.Child("additionalProperties") is { } others ? Written(others, spot with { Path = spot.Path + ".*" }, depth + 1) : null);
        foreach (var keyword in Combinations)
        {
            var members = schema.Child(keyword)?.Items().Select(member => Written(member, spot, depth + 1)).ToArray();
            Set(shape, keyword, members is { Length: > 0 } ? new JsonArray(members) : null);
        }

        return shape;
    }

    private JsonObject? PropertiesOf(ContractNode? declared, Spot spot, int depth)
    {
        if (declared is not { IsMapping: true })
        {
            return null;
        }

        var properties = new JsonObject();
        foreach (var (name, property) in declared.Entries())
        {
            var under = spot.Under(name);
            if (under.IsHidden)
            {
                Hide(property);
            }
            else if (!isInternal(name))
            {
                fields.Add(name);
                properties[name] = Written(property, under, depth + 1);
            }
        }

        return properties;
    }

    /// <summary>The names required but those hidden, and those declared nowhere here that would tell something.</summary>
    private JsonArray? RequiredOf(ContractNode? declared, JsonObject? properties, Spot spot)
    {
        JsonNode[] names = [.. (declared?.Items() ?? []).Select(item => item.Scalar()).OfType<string>()
            .Where(name => !spot.Under(name).IsHidden && (properties?.ContainsKey(name) == true || !tells(name))).Distinct(StringComparer.Ordinal).Select(name => (JsonNode)JsonValue.Create(name))];
        return names.Length == 0 ? null : new JsonArray(names);
    }

    /// <summary>The values a schema lists; none when one of them is no plain value, or names what a partner may not read.</summary>
    private JsonArray? ValuesOf(ContractNode? declared)
    {
        var values = declared?.Items().ToList() ?? [];
        return values.Count > 0 && values.TrueForAll(Untold) ? new JsonArray([.. values.Select(value => value.Json())]) : null;
    }

    private bool Untold(ContractNode value) => value.Scalar() is { } text && !tells(text);

    private static JsonNode? TypeOf(ContractNode? declared)
    {
        if (declared?.Scalar() is { } single)
        {
            return Kinds.Contains(single) ? JsonValue.Create(single) : null;
        }

        JsonNode[] several = [.. (declared?.Items() ?? []).Select(item => item.Scalar()).OfType<string>().Where(kind => Kinds.Contains(kind)).Distinct().Select(kind => (JsonNode)JsonValue.Create(kind))];
        return several.Length == 0 ? null : new JsonArray(several);
    }

    private static void Set(JsonObject shape, string keyword, JsonNode? value)
    {
        if (value is not null)
        {
            shape[keyword] = value;
        }
    }

    /// <summary>
    /// Where a schema sits in an operation that hides a field of this place: its masks, its place, its path as the masks name it,
    /// the schemas it is inside of, and what holds it, an operation or a schema, by its name. Without masks, it is a schema shared by the operations.
    /// </summary>
    private sealed record Spot(PartnerMasks? Masks, string Place, string Path, IReadOnlyList<string> Following, string Holder)
    {
        internal bool IsHidden => Masks?.Cover(new FieldSpot(Place, Path)) == true;

        internal Spot Under(string name) => this with { Path = Path.Length == 0 ? name : Path + "." + name };
    }

    /// <summary>A component referred to and not written yet, where its fields are named from, and whether its schema has another one already.</summary>
    private sealed record Awaited(string Component, ContractNode Schema, Spot Spot, int Depth, bool IsAgain);
}
