using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The fields the schemas of a contract declare, an OpenAPI one or an AsyncAPI one: each with its type, its rules and what the contract
/// says of it (<see cref="FieldMeanings"/>), a property of a property named <c>parent.child</c>, one of the items of an array
/// <c>parent[].child</c>. It follows the references <paramref name="local"/> knows and the members of <c>allOf</c>; it leaves any other
/// reference as it is, a field without type, and reads a recursive schema once: the field that refers to it again has its type but no nested
/// field. A walk past its budget of fields, nested deeper than <see cref="DepthLimit"/>, or whose schemas repeat one another beyond
/// <see cref="MostSteps"/> or <see cref="MostCharacters"/>, is refused as too large.
/// </summary>
internal sealed class SchemaFields(ShapeNodes nodes, Func<YamlNode, YamlNode?> local, Func<YamlNode, YamlNode?> sharedExample, long budget)
{
    private const int DepthLimit = 64;

    /// <summary>The schemas, properties and required names looked at: many times those of the largest contract described.</summary>
    private const long MostSteps = 5_000_000;

    /// <summary>The characters of the names, of the types and of the rules kept: a long list of values many fields share counts for each of them.</summary>
    private const long MostCharacters = 20_000_000;

    private const string Array = "array";
    private const string Null = "null";
    private static readonly string[] Combinations = ["allOf", "anyOf", "oneOf"];

    private readonly List<string> following = [];
    private readonly Dictionary<YamlNode, IReadOnlyList<YamlNode>> combined = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<YamlNode, HashSet<string>> required = new(ReferenceEqualityComparer.Instance);
    private long fields;
    private long steps;
    private long characters;
    private FieldMeanings? meanings;

    /// <summary>The fields of the properties of the object a schema declares.</summary>
    internal List<DescribedField> Of(string place, YamlNode? declared)
    {
        following.Clear();
        return Properties(place, string.Empty, declared, 0);
    }

    /// <summary>The fields of a content, those of one item, named <c>[].child</c>, when it is a list.</summary>
    internal List<DescribedField> OfContent(string place, YamlNode? declared)
    {
        following.Clear();
        var schema = Resolved(declared);
        return Kind(schema) == Array ? Properties(place, "[].", Fact(schema, "items"), 0) : Properties(place, string.Empty, declared, 0);
    }

    internal DescribedType TypeOf(YamlNode? declared) => Type(Resolved(declared));

    /// <summary>Whether the contract itself holds the schema, the members it combines and its items: none refers to another file, or to nothing.</summary>
    internal bool AreWhollyHere(YamlNode? declared)
    {
        var seen = new HashSet<YamlNode>(ReferenceEqualityComparer.Instance);
        var parts = new Queue<YamlNode>(declared is null ? [] : [declared]);
        while (parts.TryDequeue(out var part))
        {
            Step(1);
            if (Resolved(part) is not { } schema)
            {
                return false;
            }

            if (seen.Add(schema))
            {
                ShapeNodes.Items(nodes.Child(schema, "allOf")).Concat(nodes.Child(schema, "items") is { } items ? [items] : []).ToList().ForEach(parts.Enqueue);
            }
        }

        return true;
    }

    /// <summary>A field by the schema that declares it; <paramref name="beside"/>, the nodes nearer to it that may say something of it.</summary>
    internal DescribedField Field(string name, string place, YamlNode? declared, bool required, params YamlNode?[] beside)
    {
        var schema = Resolved(declared);
        if (++fields > budget)
        {
            throw TooLarge();
        }

        Step(Combined(schema).Count);
        var meaning = (meanings ??= new FieldMeanings(nodes, Fact, sharedExample)).Of([.. beside, declared], schema);
        var (type, rules) = (Type(schema), Rules(schema));
        characters += name.Length + rules.Values.Sum(value => (long)value.Length + 1)
            + ((string?[])[type.Kind, type.Items, type.Format, type.Unit, rules.Pattern, rules.Minimum?.Value, rules.Maximum?.Value]).Sum(text => (long)(text?.Length ?? 0));
        return characters <= MostCharacters ? new DescribedField(name, place, type, required, rules) { Meaning = meaning } : throw TooLarge();
    }

    private void Step(long taken)
    {
        steps += taken;
        if (steps > MostSteps)
        {
            throw TooLarge();
        }
    }

    private static ContractNotReadableException TooLarge() => new(ContractNotReadableReason.TooLarge);

    /// <summary>The fields of the properties of the object a node declares, each followed by its own nested fields.</summary>
    private List<DescribedField> Properties(string place, string prefix, YamlNode? declared, int depth)
    {
        if (depth > DepthLimit)
        {
            throw TooLarge();
        }

        var reference = nodes.Text(declared, "$ref");
        if (reference is not null && following.Contains(reference))
        {
            return [];
        }

        if (reference is not null)
        {
            following.Add(reference);
        }

        var schema = Resolved(declared);
        var asked = Required(schema);
        List<DescribedField> described = [.. PropertiesOf(schema).SelectMany(property => Nested(place, prefix + property.Key, property.Value, asked.Contains(property.Key), depth + 1))];
        if (reference is not null)
        {
            following.RemoveAt(following.Count - 1);
        }

        return described;
    }

    /// <summary>A field of the body, then the fields of its properties, or of the properties of its items when it is an array.</summary>
    private List<DescribedField> Nested(string place, string name, YamlNode declared, bool asked, int depth)
    {
        var field = Field(name, place, declared, asked);
        return field.Type.Kind == Array
            ? [field, .. Properties(place, name + "[].", Fact(Resolved(declared), "items"), depth)]
            : [field, .. Properties(place, name + ".", declared, depth)];
    }

    private DescribedType Type(YamlNode? schema)
    {
        var kind = Kind(schema);
        return new DescribedType(kind, kind == Array ? Kind(Resolved(Fact(schema, "items"))) : null, Text(schema, "format"), Text(schema, "x-unit")) { Combined = IsCombined(schema) };
    }

    /// <summary>Whether the schema combines others, or lists several types but <c>null</c>.</summary>
    private bool IsCombined(YamlNode? schema) =>
        Combinations.Any(keyword => nodes.Child(schema, keyword) is not null)
        || (nodes.Child(schema, "type") is YamlSequence listed && listed.Items.Select(ShapeNodes.Text).Count(kind => kind is not Null) > 1);

    /// <summary>
    /// The type the schema declares, the first one but <c>null</c> when it lists several; an object, or an array, when it
    /// declares none but holds properties, or items.
    /// </summary>
    private string? Kind(YamlNode? schema)
    {
        var type = Fact(schema, "type");
        var declared = type is YamlSequence listed ? listed.Items.Select(ShapeNodes.Text).FirstOrDefault(kind => kind is not null and not Null) : ShapeNodes.Text(type);
        return declared ?? (PropertiesOf(schema).Any() ? "object" : Fact(schema, "items") is not null ? Array : null);
    }

    private DescribedRules Rules(YamlNode? schema) =>
        new([.. ShapeNodes.Items(Fact(schema, "enum")).Select(ShapeNodes.Text).OfType<string>()],
            Bound(schema, "minimum", "exclusiveMinimum"),
            Bound(schema, "maximum", "exclusiveMaximum"),
            Count(schema, "minLength"),
            Count(schema, "maxLength"),
            Text(schema, "pattern"),
            Count(schema, "minItems"),
            Count(schema, "maxItems"));

    /// <summary>
    /// A bound as the contract writes it: OpenAPI 3.1 and AsyncAPI write an exclusive bound as a number of its own, OpenAPI 3.0 as a boolean
    /// beside the bound.
    /// </summary>
    private DescribedBound? Bound(YamlNode? schema, string inclusive, string exclusive)
    {
        var strict = Text(schema, exclusive);
        if (strict is not null && !bool.TryParse(strict, out _))
        {
            return new DescribedBound(strict, true);
        }

        return Text(schema, inclusive) is { } bound ? new DescribedBound(bound, ShapeNodes.IsTrue(Fact(schema, exclusive))) : null;
    }

    private int? Count(YamlNode? schema, string key) => int.TryParse(Text(schema, key), out var count) ? count : null;

    private string? Text(YamlNode? schema, string key) => ShapeNodes.Text(Fact(schema, key));

    /// <summary>A keyword of the schema, else of the first member of its <c>allOf</c> that declares it.</summary>
    private YamlNode? Fact(YamlNode? schema, string key) =>
        Combined(schema).Select(part => nodes.Child(part, key)).FirstOrDefault(fact => fact is not null);

    /// <summary>The properties of the schema, then those of the members of its <c>allOf</c>, the first of a name kept.</summary>
    private IEnumerable<KeyValuePair<string, YamlNode>> PropertiesOf(YamlNode? schema) =>
        Combined(schema).SelectMany(part => nodes.Entries(nodes.Child(part, "properties"))).Select(Looked).DistinctBy(property => property.Key);

    private KeyValuePair<string, YamlNode> Looked(KeyValuePair<string, YamlNode> property)
    {
        Step(1);
        return property;
    }

    private HashSet<string> Required(YamlNode? schema)
    {
        if (schema is null)
        {
            return [];
        }

        if (required.TryGetValue(schema, out var known))
        {
            return known;
        }

        List<string> asked = [.. Combined(schema).SelectMany(part => ShapeNodes.Items(nodes.Child(part, "required"))).Select(ShapeNodes.Text).OfType<string>()];
        Step(asked.Count);
        return required[schema] = [.. asked];
    }

    /// <summary>The schema, then the members of its <c>allOf</c>, each followed by its own: one that several combine, or that holds itself, comes once.</summary>
    private IReadOnlyList<YamlNode> Combined(YamlNode? schema)
    {
        if (schema is null)
        {
            return [];
        }

        if (combined.TryGetValue(schema, out var known))
        {
            return known;
        }

        var found = new List<YamlNode>();
        Combine(schema, found, new HashSet<YamlNode>(ReferenceEqualityComparer.Instance), 0);
        return combined[schema] = found;
    }

    private void Combine(YamlNode schema, List<YamlNode> found, HashSet<YamlNode> seen, int depth)
    {
        Step(1);
        if (depth > DepthLimit + 1 || !seen.Add(schema))
        {
            return;
        }

        found.Add(schema);
        foreach (var member in ShapeNodes.Items(nodes.Child(schema, "allOf")).Select(Resolved).OfType<YamlNode>())
        {
            Combine(member, found, seen, depth + 1);
        }
    }

    /// <summary>
    /// The schema a node declares: the one its local reference names, along a chain of references no longer than <see cref="DepthLimit"/>;
    /// none for a reference to another file, one that names nothing, or a chain that loops.
    /// </summary>
    private YamlNode? Resolved(YamlNode? declared)
    {
        var schema = declared;
        for (var hops = 0; nodes.Text(schema, "$ref") is not null; hops++)
        {
            schema = hops < DepthLimit ? local(schema!) : null;
        }

        return schema;
    }
}
