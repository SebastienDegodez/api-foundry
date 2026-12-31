using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of a contract: the facts, in the order of the contract. The walk follows the local references of
/// <c>#/components/…</c>, keeps the others as they are, and stops, as too large, beyond its budget of facts or the depth of a schema
/// (<see cref="SchemaShape"/>).
/// </summary>
internal sealed class ShapeWalk
{
    private const string Schemas = "#/components/schemas/";
    private const string Parameters = "#/components/parameters/";
    private const string Bodies = "#/components/requestBodies/";
    private const string Responses = "#/components/responses/";
    private const string Headers = "#/components/headers/";

    /// <summary>The methods of a path item, in the order swagger-parser reads them.</summary>
    private static readonly string[] Methods = ["get", "put", "post", "delete", "options", "head", "patch", "trace"];

    private readonly YamlNode root;
    private readonly ShapeNodes nodes;
    private readonly ShapeSheet facts;
    private readonly SchemaShape schemas;

    public ShapeWalk(YamlNode root, long budget, ShapeNodes nodes)
    {
        this.root = root;
        this.nodes = nodes;
        facts = new ShapeSheet(ShapeBudget.OfFacts(budget));
        schemas = new SchemaShape(nodes, facts, new SchemaReferences(
            node => Reference(node, "schemas"),
            reference => Local(reference, Schemas, "schemas"),
            reference => reference.StartsWith('#') ? new Facet(FacetKind.Unresolved, reference) : null));
    }

    public IReadOnlyList<ShapeFact> Facts()
    {
        foreach (var (path, item) in nodes.Entries(nodes.Child(root, "paths")).Where(entry => !entry.Key.StartsWith("x-", StringComparison.Ordinal)))
        {
            PathItem(path, item);
        }

        return facts.Facts;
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
        facts.Add(place, FacetKind.Operation);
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
        facts.Add(requested, FacetKind.Body);
        if (ShapeNodes.IsTrue(nodes.Child(body, "required")))
        {
            facts.Add(requested, FacetKind.Required);
        }

        Content(requested, nodes.Child(body, "content"));
    }

    /// <summary>Where a parameter sits: its place and name (<c>query</c>, <c>limit</c>); a reference to another file is its own place, never followed.</summary>
    private string ParameterPlace(YamlNode declared)
    {
        var parameter = Parameter(declared);
        var where = nodes.Text(parameter, "in");
        var name = nodes.Text(parameter, "name");
        return where is null || name is null ? "$ref\u0000" + (Reference(declared, "parameters") ?? "null") : where + "\u0000" + name;
    }

    private YamlNode Parameter(YamlNode declared) => Followed(declared, Parameters, "parameters");

    private void Response(FactPlace place, YamlNode declared)
    {
        facts.Add(place, FacetKind.Response);
        var response = Followed(declared, Responses, "responses");
        foreach (var (name, header) in nodes.Entries(nodes.Child(response, "headers")))
        {
            Declared(place.Then("header").Then(name), Followed(header, Headers, "headers"), "schema");
        }

        Content(place.Then("body"), nodes.Child(response, "content"));
    }

    private void Declared(FactPlace place, YamlNode declared, string schemaKey)
    {
        facts.Add(place, FacetKind.Parameter);
        if (ShapeNodes.IsTrue(nodes.Child(declared, "required")))
        {
            facts.Add(place, FacetKind.Required);
        }

        schemas.Describe(place, nodes.Child(declared, schemaKey));
    }

    private void Content(FactPlace place, YamlNode? content)
    {
        var schema = nodes.Child(nodes.Entries(content).Select(media => media.Value).FirstOrDefault(), "schema");
        if (schema is null)
        {
            return;
        }

        facts.Add(place, FacetKind.Body);
        schemas.Describe(place, schema);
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
