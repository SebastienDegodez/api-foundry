using Foundry.Application.Contract;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Contracts;

/// <summary>
/// One reading of a contract: the facts, in the order of the contract. The walk follows the local references of
/// <c>#/components/…</c>, keeps the others as they are, and stops, as too large, when the facts exceed its budget or a
/// place or a chain of references is deeper than <see cref="DepthLimit"/>.
/// </summary>
internal sealed class ShapeWalk(YamlNode root, long budget)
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
        foreach (var (path, item) in YamlNodes.Entries(YamlNodes.Child(root, "paths")).Where(entry => !entry.Key.StartsWith("x-", StringComparison.Ordinal)))
        {
            PathItem(path, item);
        }

        return facts;
    }

    private void PathItem(string path, YamlNode item)
    {
        foreach (var method in Methods.Where(method => YamlNodes.Child(item, method) is not null))
        {
            Operation(FactPlace.Of(new OperationKey(method.ToUpperInvariant() + " " + path)), item, YamlNodes.Child(item, method)!);
        }
    }

    private void Operation(FactPlace place, YamlNode item, YamlNode operation)
    {
        Add(place, FacetKind.Operation);
        var declared = new OrderedDictionary<string, YamlNode>();
        foreach (var parameter in YamlNodes.Items(YamlNodes.Child(item, "parameters")).Concat(YamlNodes.Items(YamlNodes.Child(operation, "parameters"))))
        {
            declared[ParameterPlace(parameter)] = Parameter(parameter);
        }

        foreach (var (key, parameter) in declared)
        {
            Declared(key.Split('\u0000').Aggregate(place.Request(), (at, segment) => at.Then(segment)), parameter, "schema");
        }

        RequestBody(place, YamlNodes.Child(operation, "requestBody"));
        foreach (var (status, response) in YamlNodes.Entries(YamlNodes.Child(operation, "responses")).Where(entry => !entry.Key.StartsWith("x-", StringComparison.Ordinal)))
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
        if (YamlNodes.IsTrue(YamlNodes.Child(body, "required")))
        {
            Add(requested, FacetKind.Required);
        }

        Content(requested, YamlNodes.Child(body, "content"));
    }

    /// <summary>Where a parameter sits: its place and name (<c>query</c>, <c>limit</c>); a reference to another file is its own place, never followed.</summary>
    private string ParameterPlace(YamlNode declared)
    {
        var parameter = Parameter(declared);
        var where = YamlNodes.Text(parameter, "in");
        var name = YamlNodes.Text(parameter, "name");
        return where is null || name is null ? "$ref\u0000" + (Reference(declared, "parameters") ?? Null) : where + "\u0000" + name;
    }

    private YamlNode Parameter(YamlNode declared) => Followed(declared, Parameters, "parameters");

    private void Response(FactPlace place, YamlNode declared)
    {
        Add(place, FacetKind.Response);
        var response = Followed(declared, Responses, "responses");
        foreach (var (name, header) in YamlNodes.Entries(YamlNodes.Child(response, "headers")))
        {
            Declared(place.Then("header").Then(name), Followed(header, Headers, "headers"), "schema");
        }

        Content(place.Then("body"), YamlNodes.Child(response, "content"));
    }

    private void Declared(FactPlace place, YamlNode declared, string schemaKey)
    {
        Add(place, FacetKind.Parameter);
        if (YamlNodes.IsTrue(YamlNodes.Child(declared, "required")))
        {
            Add(place, FacetKind.Required);
        }

        Schema(place, YamlNodes.Child(declared, schemaKey), new HashSet<string>());
    }

    private void Content(FactPlace place, YamlNode? content)
    {
        var schema = YamlNodes.Child(YamlNodes.Entries(content).Select(media => media.Value).FirstOrDefault(), "schema");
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
        if (schema is not YamlMappingNode)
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
        Enumeration(place, YamlNodes.Child(schema, "enum"));
        Properties(place, YamlNodes.Child(schema, "properties"), requiredHere);
        Schema(place.Then("[]"), YamlNodes.Child(schema, "items"), new HashSet<string>());
        YamlNodes.Items(YamlNodes.Child(schema, "allOf")).ToList().ForEach(member => Schema(place, member, requiredHere));
        Alternatives(place, "oneOf", YamlNodes.Child(schema, "oneOf"));
        Alternatives(place, "anyOf", YamlNodes.Child(schema, "anyOf"));
    }

    private void Enumeration(FactPlace place, YamlNode? values)
    {
        if (values is not YamlSequenceNode sequence)
        {
            return;
        }

        Add(place, FacetKind.Enumeration);
        sequence.Children.ToList().ForEach(value => Add(new ShapeFact(place, new Facet(FacetKind.EnumValue, YamlNodes.Text(value) ?? Null))));
    }

    private void Properties(FactPlace place, YamlNode? properties, HashSet<string> requiredHere)
    {
        foreach (var (name, property) in YamlNodes.Entries(properties))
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
        var listed = YamlNodes.Items(alternatives).Where(member => member is YamlMappingNode).ToList();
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
        .. YamlNodes.Items(YamlNodes.Child(schema, "required")).Select(YamlNodes.Text).OfType<string>(),
        .. YamlNodes.Items(YamlNodes.Child(schema, "allOf")).SelectMany(RequiredOf),
    ];

    /// <summary>The properties a member of <c>allOf</c> requires, through its reference too.</summary>
    private IEnumerable<string> RequiredOf(YamlNode member)
    {
        var reference = Reference(member, "schemas");
        var resolved = reference is null ? null : Local(reference, Schemas, "schemas");
        return YamlNodes.Items(YamlNodes.Child(resolved ?? member, "required")).Select(YamlNodes.Text).OfType<string>();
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

    private static List<string> Types(YamlNode schema)
    {
        var type = YamlNodes.Child(schema, "type");
        var types = type is YamlSequenceNode sequence ? sequence.Children.Select(YamlNodes.Text).OfType<string>() : new[] { YamlNodes.Text(type) }.OfType<string>();
        return [.. types, .. YamlNodes.IsTrue(YamlNodes.Child(schema, "nullable")) ? new[] { Null } : []];
    }

    /// <summary>The component a local reference names, when it is one; the declared node itself otherwise.</summary>
    private YamlNode Followed(YamlNode declared, string prefix, string kind)
    {
        var reference = Reference(declared, kind);
        return reference is null ? declared : Local(reference, prefix, kind) ?? declared;
    }

    private YamlNode? Local(string reference, string prefix, string kind) =>
        reference.StartsWith(prefix, StringComparison.Ordinal)
            ? YamlNodes.Child(YamlNodes.Path(root, "components", kind), reference[prefix.Length..])
            : null;

    /// <summary>
    /// The <c>$ref</c> of a node as swagger-parser gives it: a bare name is a component of the kind, a reference to
    /// another file starts with <c>./</c>.
    /// </summary>
    private static string? Reference(YamlNode node, string kind)
    {
        var written = YamlNodes.Text(node, "$ref");
        return written switch
        {
            null => null,
            _ when !written.Contains('.', StringComparison.Ordinal) && !written.Contains('/', StringComparison.Ordinal) => "#/components/" + kind + "/" + written,
            _ when written.StartsWith('#') || written.StartsWith("http", StringComparison.Ordinal) || written.StartsWith('/') || written.StartsWith("./", StringComparison.Ordinal) || written.StartsWith("../", StringComparison.Ordinal) => written,
            _ => "./" + written,
        };
    }
}
