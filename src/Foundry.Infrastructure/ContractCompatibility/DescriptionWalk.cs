using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of the operations of a contract (FR-103): each operation of its paths, in the order of the contract, with the
/// fields of its request, its responses with their fields (FR-503) and the accesses that open it (FR-502). The parameters come first, those of the path item then those of the operation, one of the
/// operation replacing one of the path item of the same place and name; then the properties of the body of its first media
/// type, a property of a property named <c>parent.child</c>, a property of the items of an array <c>parent[].child</c>. The
/// walk follows the local references of <c>#/components/…</c> and the members of <c>allOf</c>; it leaves a reference to
/// another file as it is, a field without type, and reads a recursive schema once: the field that refers to it again has
/// its type but no nested field. A walk past its budget of fields, or nested deeper than <see cref="DepthLimit"/>, is
/// refused as too large. What the contract says of each field is read beside it (<see cref="FieldMeanings"/>).
/// </summary>
internal sealed class DescriptionWalk(YamlNode root, ShapeNodes nodes, long budget)
{
    private const int DepthLimit = 64;
    private const string Body = "body";
    private const string Array = "array";
    private const string Null = "null";

    /// <summary>The most accesses kept of an operation: an operation declares one or two.</summary>
    private const int MostAccesses = 20;
    private static readonly string[] Combinations = ["allOf", "anyOf", "oneOf"];

    /// <summary>The methods of a path item, in the order the shape of a contract reads them.</summary>
    private static readonly string[] Methods = ["get", "put", "post", "delete", "options", "head", "patch", "trace"];

    /// <summary>The characters of the texts of a field that weigh as much as one more field: a long text a schema repeats counts each time.</summary>
    private const int CharactersPerField = 1000;

    private readonly List<string> following = [];
    private long fields;

    /// <summary>The walk of the fields of the responses, on a budget of its own: too many of them never refuse the contract.</summary>
    private DescriptionWalk? answers;

    private FieldMeanings? meanings;

    public ContractDescription Description() =>
        new([.. nodes.Entries(nodes.Child(root, "paths"))
            .Where(path => !path.Key.StartsWith("x-", StringComparison.Ordinal))
            .SelectMany(path => Methods.Where(method => nodes.Child(path.Value, method) is not null)
                .Select(method => Operation(method, path.Key, path.Value, nodes.Child(path.Value, method)!)))])
        {
            Description = Written(nodes.Path(root, "info", "description")),
            License = nodes.Path(root, "info", "license") is null ? null : new DescribedLicense(Written(nodes.Path(root, "info", "license", "name")), Written(nodes.Path(root, "info", "license", "url"))),
        };

    private DescribedOperation Operation(string method, string path, YamlNode item, YamlNode operation)
    {
        var responses = nodes.Entries(nodes.Child(operation, "responses")).Where(response => !response.Key.StartsWith("x-", StringComparison.Ordinal)).ToList();
        var security = nodes.Child(operation, "security") ?? nodes.Child(root, "security");
        var walk = answers ??= new DescriptionWalk(root, nodes, budget);
        var answered = responses.Select(response => walk.Answer(response.Key, response.Value)).ToList();
        return new(method.ToUpperInvariant() + " " + path,
            nodes.Text(operation, "operationId"),
            ShapeNodes.Items(nodes.Child(operation, "tags")).Select(ShapeNodes.Text).FirstOrDefault(tag => tag is not null),
            [.. Parameters(item, operation), .. RequestBody(nodes.Child(operation, "requestBody"))])
        {
            Description = Written(nodes.Child(operation, "description")) ?? Written(nodes.Child(operation, "summary")),
            Responses = [.. responses.Select(response => response.Key)],
            Security = Accesses(security),
            SecurityOptional = ShapeNodes.Items(security).Any(access => access is YamlMapping { Entries.Count: 0 }),
            Answers = [.. answered.Select(answer => answer.Answer)],
            ResponseFields = [.. answered.SelectMany(answer => answer.Fields)],
        };
    }

    /// <summary>The accesses of a <c>security</c>, any of which opens the operation; the empty one, which asks for nothing, is left out.</summary>
    private List<string> Accesses(YamlNode? security) =>
        [.. ShapeNodes.Items(security).Select(access => string.Join(" + ", nodes.Entries(access).Select(scheme => Scheme(scheme.Key))))
            .Where(access => access.Length > 0).Distinct().Take(MostAccesses)];

    /// <summary>A security scheme by its type and what tells it apart: <c>http bearer</c>, <c>apiKey header X-Api-Key</c>, <c>oauth2</c>.</summary>
    private string Scheme(string name)
    {
        var declared = nodes.Child(nodes.Path(root, "components", "securitySchemes"), name);
        var scheme = declared is null ? null : Local(declared, "securitySchemes") ?? declared;
        return nodes.Text(scheme, "type") switch
        {
            null => "undefined " + name,
            "http" => "http " + nodes.Text(scheme, "scheme"),
            "apiKey" => "apiKey " + nodes.Text(scheme, "in") + " " + nodes.Text(scheme, "name"),
            { } type => type,
        };
    }

    /// <summary>
    /// A response and the fields of its first media type, each at the place <c>response 200</c> of its status (FR-602). It is said
    /// unreadable, and has no field, when a part of it is in another file, when it cannot be read, or once the fields of the
    /// responses are more than the budget: only the fields of the requests keep a contract from being described.
    /// </summary>
    private (DescribedAnswer Answer, List<DescribedField> Fields) Answer(string status, YamlNode declared)
    {
        following.Clear();
        var unread = new DescribedAnswer(status, null) { Readable = false };
        try
        {
            if (Resolved(declared, "responses") is not { } response)
            {
                return (unread, []);
            }

            unread = unread with { Description = Written(nodes.Child(response, "description")) };
            var described = unread with { Readable = true };
            if (!MediaTypes(response).Any())
            {
                return (described, []);
            }

            var schema = BodyOf(response);
            return IsWhollyHere(schema) ? (described with { Type = Type(Resolved(schema)) }, AnsweredFields("response " + status, schema)) : (unread, []);
        }
        catch (ContractNotReadableException)
        {
            return (unread, []);
        }
    }

    /// <summary>The fields of the body of a response, those of one item when it is a list.</summary>
    private List<DescribedField> AnsweredFields(string place, YamlNode? declared)
    {
        var schema = Resolved(declared);
        return Kind(schema) == Array ? Properties(place, "[].", Fact(schema, "items", 0), 0) : Properties(place, string.Empty, declared, 0);
    }

    /// <summary>Whether the contract itself holds the schema, the members it combines and its items: none refers to another file, or to nothing.</summary>
    private bool IsWhollyHere(YamlNode? declared)
    {
        var seen = new HashSet<YamlNode>(ReferenceEqualityComparer.Instance);
        var parts = new Queue<YamlNode>(declared is null ? [] : [declared]);
        while (parts.TryDequeue(out var part))
        {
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

    /// <summary>The text a contract writes, trimmed, as written (never interpreted); none when it is not a text or is blank (EP-001-S18).</summary>
    private static string? Written(YamlNode? node) => ShapeNodes.Text(node)?.Trim() is { Length: > 0 } text ? text : null;

    /// <summary>The parameters of the path item, then of the operation, one per place and name, the operation's last.</summary>
    private List<DescribedField> Parameters(YamlNode item, YamlNode operation)
    {
        var declared = new OrderedDictionary<(string Place, string Name), YamlNode>();
        foreach (var parameter in ShapeNodes.Items(nodes.Child(item, "parameters")).Concat(ShapeNodes.Items(nodes.Child(operation, "parameters"))).Select(Parameter))
        {
            Declare(declared, parameter);
        }

        return [.. declared.Select(parameter =>
            Field(parameter.Key.Name, parameter.Key.Place, nodes.Child(parameter.Value, "schema"), ShapeNodes.IsTrue(nodes.Child(parameter.Value, "required")), parameter.Value))];
    }

    private void Declare(OrderedDictionary<(string Place, string Name), YamlNode> declared, YamlNode parameter)
    {
        if (nodes.Text(parameter, "in") is { } place && nodes.Text(parameter, "name") is { } name)
        {
            declared[(place, name)] = parameter;
        }
    }

    private YamlNode Parameter(YamlNode declared) => Local(declared, "parameters") ?? declared;

    private List<DescribedField> RequestBody(YamlNode? declared)
    {
        var body = declared is null ? null : Local(declared, "requestBodies") ?? declared;
        return Properties(Body, string.Empty, BodyOf(body), 0);
    }

    /// <summary>The schema of the first media type of a body.</summary>
    private YamlNode? BodyOf(YamlNode? declared) =>
        nodes.Child(MediaTypes(declared).FirstOrDefault(), "schema");

    /// <summary>What a body declares for each media type (<c>application/json</c>), its extensions left out.</summary>
    private IEnumerable<YamlNode> MediaTypes(YamlNode? declared) =>
        nodes.Entries(nodes.Child(declared, "content")).Where(media => media.Key.Contains('/', StringComparison.Ordinal)).Select(media => media.Value);

    /// <summary>The fields of the properties of the object a node declares, each followed by its own nested fields.</summary>
    private List<DescribedField> Properties(string place, string prefix, YamlNode? declared, int depth)
    {
        if (depth > DepthLimit)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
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
        var required = Required(schema, 0);
        List<DescribedField> described = [.. PropertiesOf(schema, 0).SelectMany(property => Nested(place, prefix + property.Key, property.Value, required.Contains(property.Key), depth + 1))];
        if (reference is not null)
        {
            following.RemoveAt(following.Count - 1);
        }

        return described;
    }

    /// <summary>A field of the body, then the fields of its properties, or of the properties of its items when it is an array.</summary>
    private List<DescribedField> Nested(string place, string name, YamlNode declared, bool required, int depth)
    {
        var schema = Resolved(declared);
        var field = Field(name, place, declared, required);
        return field.Type.Kind == Array
            ? [field, .. Properties(place, name + "[].", Fact(schema, "items", 0), depth)]
            : [field, .. Properties(place, name + ".", declared, depth)];
    }

    private DescribedField Field(string name, string place, YamlNode? declared, bool required, YamlNode? parameter = null)
    {
        var schema = Resolved(declared);
        var meaning = (meanings ??= new FieldMeanings(nodes, (node, key) => Fact(node, key, 0), example => Resolved(example, "examples"))).Of(parameter, declared, schema);
        fields += 1 + ((meaning?.Description?.Length ?? 0) + (meaning?.Default?.Length ?? 0) + (meaning?.Example?.Length ?? 0)) / CharactersPerField;
        if (fields > budget)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        return new DescribedField(name, place, Type(schema), required, Rules(schema)) { Meaning = meaning };
    }

    private DescribedType Type(YamlNode? schema)
    {
        var kind = Kind(schema);
        return new DescribedType(kind, kind == Array ? Kind(Resolved(Fact(schema, "items", 0))) : null, Text(schema, "format"), Text(schema, "x-unit")) { Combined = IsCombined(schema) };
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
        var type = Fact(schema, "type", 0);
        var declared = type is YamlSequence listed ? listed.Items.Select(ShapeNodes.Text).FirstOrDefault(kind => kind is not null and not Null) : ShapeNodes.Text(type);
        return declared ?? (PropertiesOf(schema, 0).Any() ? "object" : Fact(schema, "items", 0) is not null ? Array : null);
    }

    private DescribedRules Rules(YamlNode? schema) =>
        new([.. ShapeNodes.Items(Fact(schema, "enum", 0)).Select(ShapeNodes.Text).OfType<string>()],
            Bound(schema, "minimum", "exclusiveMinimum"),
            Bound(schema, "maximum", "exclusiveMaximum"),
            Count(schema, "minLength"),
            Count(schema, "maxLength"),
            Text(schema, "pattern"),
            Count(schema, "minItems"),
            Count(schema, "maxItems"));

    /// <summary>
    /// A bound as the contract writes it: OpenAPI 3.1 writes an exclusive bound as a number of its own, 3.0 as a boolean
    /// beside the bound.
    /// </summary>
    private DescribedBound? Bound(YamlNode? schema, string inclusive, string exclusive)
    {
        var strict = Text(schema, exclusive);
        if (strict is not null && !bool.TryParse(strict, out _))
        {
            return new DescribedBound(strict, true);
        }

        return Text(schema, inclusive) is { } bound ? new DescribedBound(bound, ShapeNodes.IsTrue(Fact(schema, exclusive, 0))) : null;
    }

    private int? Count(YamlNode? schema, string key) => int.TryParse(Text(schema, key), out var count) ? count : null;

    private string? Text(YamlNode? schema, string key) => ShapeNodes.Text(Fact(schema, key, 0));

    /// <summary>A keyword of the schema, else of the first member of its <c>allOf</c> that declares it.</summary>
    private YamlNode? Fact(YamlNode? schema, string key, int depth) =>
        nodes.Child(schema, key) ?? Members(schema, depth).Select(member => Fact(member, key, depth + 1)).FirstOrDefault(fact => fact is not null);

    /// <summary>The properties of the schema, then those of the members of its <c>allOf</c>, the first of a name kept.</summary>
    private IEnumerable<KeyValuePair<string, YamlNode>> PropertiesOf(YamlNode? schema, int depth) =>
        nodes.Entries(nodes.Child(schema, "properties")).Concat(Members(schema, depth).SelectMany(member => PropertiesOf(member, depth + 1))).DistinctBy(property => property.Key);

    private HashSet<string> Required(YamlNode? schema, int depth) =>
        [.. ShapeNodes.Items(nodes.Child(schema, "required")).Select(ShapeNodes.Text).OfType<string>(), .. Members(schema, depth).SelectMany(member => Required(member, depth + 1))];

    /// <summary>The members of <c>allOf</c>, read no deeper than <see cref="DepthLimit"/>: members that hold one another end there.</summary>
    private IEnumerable<YamlNode> Members(YamlNode? schema, int depth) =>
        depth > DepthLimit ? [] : ShapeNodes.Items(nodes.Child(schema, "allOf")).Select(member => Resolved(member)).OfType<YamlNode>();

    /// <summary>
    /// The schema, or the component of this kind, a node declares: the one its local reference names, along a chain of references no longer than
    /// <see cref="DepthLimit"/>; none for a reference to another file, one that names nothing, or a chain that loops.
    /// </summary>
    private YamlNode? Resolved(YamlNode? declared, string kind = "schemas")
    {
        var schema = declared;
        for (var hops = 0; nodes.Text(schema, "$ref") is not null; hops++)
        {
            schema = hops < DepthLimit ? Local(schema!, kind) : null;
        }

        return schema;
    }

    /// <summary>The component a local reference of this kind names (<c>#/components/schemas/Refund</c>); none otherwise.</summary>
    private YamlNode? Local(YamlNode declared, string kind)
    {
        var prefix = "#/components/" + kind + "/";
        var reference = nodes.Text(declared, "$ref");
        return reference is not null && reference.StartsWith(prefix, StringComparison.Ordinal)
            ? nodes.Child(nodes.Path(root, "components", kind), reference[prefix.Length..])
            : null;
    }
}
