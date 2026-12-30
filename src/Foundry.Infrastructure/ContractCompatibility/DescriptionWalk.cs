using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of the operations of a contract (FR-103): each operation of its paths, in the order of the contract, with the
/// fields of its request, its responses with their fields (FR-503) and the accesses that open it (FR-502). The parameters come first, those of the path item then those of the operation, one of the
/// operation replacing one of the path item of the same place and name; then the properties of the body of its first media
/// type, a property of a property named <c>parent.child</c>, a property of the items of an array <c>parent[].child</c>. The
/// schemas are read by <see cref="SchemaFields"/>, which follows the local references of <c>#/components/…</c>.
/// </summary>
internal sealed class DescriptionWalk(YamlNode root, ShapeNodes nodes, long budget)
{
    private const int DepthLimit = 64;
    private const string Body = "body";

    /// <summary>The most accesses kept of an operation: an operation declares one or two.</summary>
    private const int MostAccesses = 20;

    /// <summary>The methods of a path item, in the order the shape of a contract reads them.</summary>
    private static readonly string[] Methods = ["get", "put", "post", "delete", "options", "head", "patch", "trace"];

    private SchemaFields? requests;

    /// <summary>The fields of the responses, on a budget of their own: too many of them never refuse the contract.</summary>
    private SchemaFields? answers;

    private SchemaFields Requests => requests ??= Fields();

    private SchemaFields Answers => answers ??= Fields();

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
        var answered = responses.Select(response => Answer(response.Key, response.Value)).ToList();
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
            return Answers.AreWhollyHere(schema) ? (described with { Type = Answers.TypeOf(schema) }, Answers.OfContent("response " + status, schema)) : (unread, []);
        }
        catch (ContractNotReadableException)
        {
            return (unread, []);
        }
    }

    private SchemaFields Fields() => new(nodes, declared => Local(declared, "schemas"), example => Resolved(example, "examples"), budget);

    /// <summary>The text a contract writes, trimmed, as written (never interpreted); none when it is not a text or is blank (EP-001-S18).</summary>
    private static string? Written(YamlNode? node) => ShapeNodes.Text(node)?.Trim() is { Length: > 0 } text ? text : null;

    /// <summary>The parameters of the path item, then of the operation, one per place and name, the operation's last.</summary>
    private List<DescribedField> Parameters(YamlNode item, YamlNode operation)
    {
        var declared = new OrderedDictionary<(string Place, string Name), (YamlNode Declared, YamlNode Parameter)>();
        foreach (var parameter in ShapeNodes.Items(nodes.Child(item, "parameters")).Concat(ShapeNodes.Items(nodes.Child(operation, "parameters"))))
        {
            Declare(declared, parameter);
        }

        return [.. declared.Select(parameter =>
            Requests.Field(parameter.Key.Name, parameter.Key.Place, nodes.Child(parameter.Value.Parameter, "schema"), ShapeNodes.IsTrue(nodes.Child(parameter.Value.Parameter, "required")), parameter.Value.Declared, parameter.Value.Parameter))];
    }

    private void Declare(OrderedDictionary<(string Place, string Name), (YamlNode Declared, YamlNode Parameter)> declared, YamlNode written)
    {
        var parameter = Local(written, "parameters") ?? written;
        if (nodes.Text(parameter, "in") is { } place && nodes.Text(parameter, "name") is { } name)
        {
            declared[(place, name)] = (written, parameter);
        }
    }

    private List<DescribedField> RequestBody(YamlNode? declared)
    {
        var body = declared is null ? null : Local(declared, "requestBodies") ?? declared;
        return Requests.Of(Body, BodyOf(body));
    }

    /// <summary>The schema of the first media type of a body.</summary>
    private YamlNode? BodyOf(YamlNode? declared) =>
        nodes.Child(MediaTypes(declared).FirstOrDefault(), "schema");

    /// <summary>What a body declares for each media type (<c>application/json</c>), its extensions left out.</summary>
    private IEnumerable<YamlNode> MediaTypes(YamlNode? declared) =>
        nodes.Entries(nodes.Child(declared, "content")).Where(media => media.Key.Contains('/', StringComparison.Ordinal)).Select(media => media.Value);

    /// <summary>
    /// The schema, or the component of this kind, a node declares: the one its local reference names, along a chain of references no longer than
    /// <see cref="DepthLimit"/>; none for a reference to another file, one that names nothing, or a chain that loops.
    /// </summary>
    private YamlNode? Resolved(YamlNode? declared, string kind)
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
