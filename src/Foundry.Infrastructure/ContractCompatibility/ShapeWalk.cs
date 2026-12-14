using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of a contract: the facts, in the order of the contract. The walk follows the local references of
/// <c>#/components/…</c>, keeps the others as they are, and stops, as too large, when the facts exceed its budget or a
/// place or a chain of references is deeper than <see cref="DepthLimit"/>.
/// </summary>
internal sealed class ShapeWalk(YamlNode root, long budget, ShapeNodes nodes)
{
    private const int DepthLimit = 64;
    private const string Schemas = "#/components/schemas/";
    private const string Parameters = "#/components/parameters/";
    private const string Bodies = "#/components/requestBodies/";
    private const string Responses = "#/components/responses/";
    private const string Headers = "#/components/headers/";
    private const string Null = "null";

    /// <summary>The methods of a path item, in the order swagger-parser reads them.</summary>
    private static readonly string[] Methods = ["get", "put", "post", "delete", "options", "head", "patch", "trace"];

    private readonly List<ShapeFact> facts = [];
    private readonly List<string> following = [];

    public List<ShapeFact> Facts()
    {
        foreach (var (path, item) in nodes.Entries(nodes.Child(root, "paths")).Where(entry => !entry.Key.StartsWith("x-", StringComparison.Ordinal)))
        {
            PathItem(path, item);
        }

        return facts;
    }

    /// <summary>Each operation of the paths, written <c>VERB /path</c> as the facts place it, with its <c>operationId</c>.</summary>
    public static IReadOnlyList<IdentifiedOperation> Operations(YamlNode root, ShapeNodes nodes) =>
        [.. nodes.Entries(nodes.Child(root, "paths")).Where(entry => !entry.Key.StartsWith("x-", StringComparison.Ordinal))
            .SelectMany(entry => Methods.Where(method => nodes.Child(entry.Value, method) is not null).Select(method =>
                new IdentifiedOperation(method.ToUpperInvariant() + " " + entry.Key, nodes.Text(nodes.Child(entry.Value, method), "operationId"))))];

    private void PathItem(string path, YamlNode item)
    {
        foreach (var method in Methods.Where(method => nodes.Child(item, method) is not null))
        {
            Operation(FactPlace.Of(new OperationKey(method.ToUpperInvariant() + " " + path)), item, nodes.Child(item, method)!);
        }
    }

    private void Operation(FactPlace place, YamlNode item, YamlNode operation)
    {
        Add(place, FacetKind.Operation);
        var declared = new OrderedDictionary<string, YamlNode>();
        foreach (var parameter in ShapeNodes.Items(nodes.Child(item, "parameters")).Concat(ShapeNodes.Items(nodes.Child(operation, "parameters"))))
        {
            declared[ParameterPlace(parameter)] = Parameter(parameter);
        }

        foreach (var (key, parameter) in declared)
        {
            Declared(key.Split('\u0000').Aggregate(place.Request(), (at, segment) => at.Then(segment)), parameter, "schema");
        }

        RequestBody(place, nodes.Child(operation, "requestBody"));
        foreach (var (status, response) in nodes.Entries(nodes.Child(operation, "responses")).Where(entry => !entry.Key.StartsWith("x-", StringComparison.Ordinal)))
        {
            Response(place.Response(status), response);
        }
    }

    private void RequestBody(FactPlace place, YamlNode? declared)
    {
        if (declared is null)
        {
            return;
        }

        var body = Followed(declared, Bodies, "requestBodies");
        var requested = place.Request().Then("body");
        Add(requested, FacetKind.Body);
        if (ShapeNodes.IsTrue(nodes.Child(body, "required")))
        {
            Add(requested, FacetKind.Required);
        }

        Content(requested, nodes.Child(body, "content"));
    }

    /// <summary>Where a parameter sits: its place and name (<c>query</c>, <c>limit</c>); a reference to another file is its own place, never followed.</summary>
    private string ParameterPlace(YamlNode declared)
    {
        var parameter = Parameter(declared);
        var where = nodes.Text(parameter, "in");
        var name = nodes.Text(parameter, "name");
        return where is null || name is null ? "$ref\u0000" + (Reference(declared, "parameters") ?? Null) : where + "\u0000" + name;
    }

    private YamlNode Parameter(YamlNode declared) => Followed(declared, Parameters, "parameters");

    private void Response(FactPlace place, YamlNode declared)
    {
        Add(place, FacetKind.Response);
        var response = Followed(declared, Responses, "responses");
        foreach (var (name, header) in nodes.Entries(nodes.Child(response, "headers")))
        {
            Declared(place.Then("header").Then(name), Followed(header, Headers, "headers"), "schema");
        }

        Content(place.Then("body"), nodes.Child(response, "content"));
    }

    private void Declared(FactPlace place, YamlNode declared, string schemaKey)
    {
        Add(place, FacetKind.Parameter);
        if (ShapeNodes.IsTrue(nodes.Child(declared, "required")))
        {
            Add(place, FacetKind.Required);
        }

        Schema(place, nodes.Child(declared, schemaKey), new HashSet<string>());
    }

    private void Content(FactPlace place, YamlNode? content)
    {
        var schema = nodes.Child(nodes.Entries(content).Select(media => media.Value).FirstOrDefault(), "schema");
        if (schema is null)
        {
            return;
        }

        Add(place, FacetKind.Body);
        Schema(place, schema, new HashSet<string>());
    }

    /// <summary>The facts of a schema at its place; <paramref name="required"/> names the properties the schema holding this one through <c>allOf</c> requires.</summary>
    private void Schema(FactPlace place, YamlNode? schema, IReadOnlySet<string> required)
    {
        if (schema is not YamlMapping)
        {
            return;
        }

        if (place.Segments.Count > DepthLimit)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        var reference = Reference(schema, "schemas");
        if (reference is not null)
        {
            Referenced(place, reference, required);
            return;
        }

        Described(place, schema, RequiredHere(schema, required));
    }

    private void Described(FactPlace place, YamlNode schema, HashSet<string> requiredHere)
    {
        var types = Types(schema);
        if (types.Any(type => type != Null))
        {
            Add(place, FacetKind.Typed);
        }

        types.ForEach(type => Add(place, type));
        Enumeration(place, nodes.Child(schema, "enum"));
        Properties(place, nodes.Child(schema, "properties"), requiredHere);
        Schema(place.Then("[]"), nodes.Child(schema, "items"), new HashSet<string>());
        ShapeNodes.Items(nodes.Child(schema, "allOf")).ToList().ForEach(member => Schema(place, member, requiredHere));
        Alternatives(place, "oneOf", nodes.Child(schema, "oneOf"));
        Alternatives(place, "anyOf", nodes.Child(schema, "anyOf"));
    }

    private void Enumeration(FactPlace place, YamlNode? values)
    {
        if (values is not YamlSequence sequence)
        {
            return;
        }

        Add(place, FacetKind.Enumeration);
        sequence.Items.ToList().ForEach(value => Add(new ShapeFact(place, new Facet(FacetKind.EnumValue, EnumText(value)))));
    }

    /// <summary>An enum value as text: a plain <c>~</c>, <c>null</c> or empty scalar is the null of YAML, written <c>null</c>.</summary>
    private static string EnumText(YamlNode value) =>
        value is YamlScalar { Plain: true, Value: "" or "~" or "null" or "Null" or "NULL" } or not YamlScalar ? Null : ((YamlScalar)value).Value;

    private void Properties(FactPlace place, YamlNode? properties, HashSet<string> requiredHere)
    {
        foreach (var (name, property) in nodes.Entries(properties))
        {
            Add(place.Then(name), FacetKind.Property);
            AddWhen(requiredHere.Contains(name), place.Then(name), FacetKind.Required);
            Schema(place.Then(name), property, new HashSet<string>());
        }
    }

    /// <summary>
    /// Each alternative of <c>oneOf</c> or <c>anyOf</c> at a place of its own (<c>[oneOf]</c> › <c>Paypal</c>), named by
    /// the schema it references or its rank, so an alternative removed or added holds its facts.
    /// </summary>
    private void Alternatives(FactPlace place, string keyword, YamlNode? alternatives)
    {
        var listed = ShapeNodes.Items(alternatives).Where(member => member is YamlMapping).ToList();
        for (var rank = 0; rank < listed.Count; rank++)
        {
            var reference = Reference(listed[rank], "schemas");
            var name = reference is null ? "#" + rank : Named(reference);
            Add(new ShapeFact(place.Alternative(keyword, name), new Facet(FacetKind.Alternative, name)));
            Schema(place.Alternative(keyword, name), listed[rank], new HashSet<string>());
        }
    }

    private HashSet<string> RequiredHere(YamlNode schema, IReadOnlySet<string> required) =>
    [
        .. required,
        .. ShapeNodes.Items(nodes.Child(schema, "required")).Select(ShapeNodes.Text).OfType<string>(),
        .. ShapeNodes.Items(nodes.Child(schema, "allOf")).SelectMany(RequiredOf),
    ];

    /// <summary>The properties a member of <c>allOf</c> requires, through its reference too.</summary>
    private IEnumerable<string> RequiredOf(YamlNode member)
    {
        var reference = Reference(member, "schemas");
        var resolved = reference is null ? null : Local(reference, Schemas, "schemas");
        return ShapeNodes.Items(nodes.Child(resolved ?? member, "required")).Select(ShapeNodes.Text).OfType<string>();
    }

    private void Referenced(FactPlace place, string reference, IReadOnlySet<string> required)
    {
        var target = Local(reference, Schemas, "schemas");
        AddWhen(target is null && reference.StartsWith('#'), place, new Facet(FacetKind.Unresolved, reference));
        if (target is null)
        {
            return;
        }

        Add(new ShapeFact(place, new Facet(FacetKind.Named, Named(reference))));
        if (following.Contains(reference))
        {
            return;
        }

        if (following.Count >= DepthLimit)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        following.Add(reference);
        Schema(place, target, required);
        following.RemoveAt(following.Count - 1);
    }

    private void Add(FactPlace place, FacetKind kind) => Add(new ShapeFact(place, Facet.Of(kind)));

    private void AddWhen(bool condition, FactPlace place, FacetKind kind)
    {
        if (condition)
        {
            Add(place, kind);
        }
    }

    private void AddWhen(bool condition, FactPlace place, Facet facet)
    {
        if (condition)
        {
            Add(new ShapeFact(place, facet));
        }
    }

    /// <summary>A type; <c>null</c> (3.1) or <c>nullable</c> (3.0) is the nullable fact.</summary>
    private void Add(FactPlace place, string type) =>
        Add(type == Null ? new ShapeFact(place, Facet.Of(FacetKind.Nullable)) : new ShapeFact(place, new Facet(FacetKind.Type, type)));

    private void Add(ShapeFact fact)
    {
        if (facts.Count >= budget)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        facts.Add(fact);
    }

    /// <summary>The name a reference gives its schema: <c>Order</c>.</summary>
    private static string Named(string reference) => reference[(reference.LastIndexOf('/') + 1)..];

    private List<string> Types(YamlNode schema)
    {
        var type = nodes.Child(schema, "type");
        var types = type is YamlSequence sequence ? sequence.Items.Select(ShapeNodes.Text).OfType<string>() : new[] { ShapeNodes.Text(type) }.OfType<string>();
        return [.. types, .. ShapeNodes.IsTrue(nodes.Child(schema, "nullable")) ? new[] { Null } : []];
    }

    /// <summary>The component a local reference names, when it is one; the declared node itself otherwise.</summary>
    private YamlNode Followed(YamlNode declared, string prefix, string kind)
    {
        var reference = Reference(declared, kind);
        return reference is null ? declared : Local(reference, prefix, kind) ?? declared;
    }

    private YamlNode? Local(string reference, string prefix, string kind) =>
        reference.StartsWith(prefix, StringComparison.Ordinal)
            ? nodes.Child(nodes.Path(root, "components", kind), reference[prefix.Length..])
            : null;

    /// <summary>
    /// The <c>$ref</c> of a node as swagger-parser gives it: a bare name is a component of the kind, a reference to
    /// another file starts with <c>./</c>.
    /// </summary>
    private string? Reference(YamlNode node, string kind)
    {
        var written = nodes.Text(node, "$ref");
        return written switch
        {
            null => null,
            _ when !written.Contains('.', StringComparison.Ordinal) && !written.Contains('/', StringComparison.Ordinal) => "#/components/" + kind + "/" + written,
            _ when written.StartsWith('#') || written.StartsWith("http", StringComparison.Ordinal) || written.StartsWith('/') || written.StartsWith("./", StringComparison.Ordinal) || written.StartsWith("../", StringComparison.Ordinal) => written,
            _ => "./" + written,
        };
    }
}
