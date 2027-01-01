using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>One pass over the node tree, in document order.</summary>
internal sealed class OutlineWalk(int allowance)
{
    private static readonly HashSet<string> Methods = ["get", "put", "post", "delete", "options", "head", "patch", "trace"];
    private static readonly HashSet<string> ChangesState = ["post", "put", "patch", "delete"];
    private static readonly HashSet<string> Loopback = ["localhost", "127.0.0.1", "[::1]"];
    private static readonly string[] Bounds = ["maxLength", "enum", "const", "format", "pattern"];
    private const string PlainHttp = "http://";

    /// <summary>
    /// Characters the pointers of a document may take together: every node keeps its own, so one long key costs its length at
    /// each node under it. The public contract of GitHub, larger than the text limit of the audit, takes less than half of it.
    /// </summary>
    private const long PointerAllowance = 100_000_000;

    private readonly HashSet<YamlNode> ancestry = new(ReferenceEqualityComparer.Instance);
    private readonly RequestReach requests = new();
    private readonly List<(ContractMark Mark, InputPath? Path)> marks = [];
    private readonly List<(PropertyName Name, InputPath? Path)> inputs = [];
    private readonly Dictionary<string, string?> firstMethods = new(StringComparer.Ordinal);
    private readonly Dictionary<YamlNode, (bool Unsecured, bool Scoped)> requirements = new(ReferenceEqualityComparer.Instance);
    private YamlMapping root = new(1);
    private RequestBodyConstraints bodies = new(new LocalReferences(new YamlMapping(1)));
    private ReadOnlySchemas readOnly = new(new LocalReferences(new YamlMapping(1)));
    private int budget = allowance;
    private long pointers = PointerAllowance;
    private int readOnlyDepth;

    public List<OperationOutline> Operations { get; } = [];

    public List<Reference> References { get; } = [];

    public HashSet<string> Declared { get; } = [];

    public List<PropertyName> Names { get; } = [];

    /// <summary>The marks in document order; one that holds only for an input is kept when a request takes its node.</summary>
    public IReadOnlyList<ContractMark> Marks() => [.. marks.Where(found => Taken(found.Path)).Select(found => found.Mark)];

    /// <summary>The names a request takes, in document order.</summary>
    public IReadOnlyList<PropertyName> Inputs() => [.. inputs.Where(found => Taken(found.Path)).Select(found => found.Name)];

    public void Visit(YamlMapping document)
    {
        var references = new LocalReferences(document);
        root = document;
        bodies = new RequestBodyConstraints(references);
        readOnly = new ReadOnlySchemas(references);
        VisitMapping(document, []);
        requests.Follow();
    }

    private bool Taken(InputPath? path) => path is null || requests.Take(path);

    public static bool IsMethod(string key) => Methods.Contains(key);

    private void VisitNode(YamlNode node, List<string> path)
    {
        if (node is YamlMapping mapping)
        {
            VisitMapping(mapping, path);
        }
        if (node is YamlSequence sequence)
        {
            Enter(sequence);
            sequence.Items.ForEach(item => VisitNode(item, path));
            ancestry.Remove(sequence);
        }
    }

    private void VisitMapping(YamlMapping mapping, List<string> path)
    {
        Enter(mapping);
        Spell(path.Sum(key => key.Length));
        RequireUniqueKeys(mapping);
        Parameter(mapping, path);
        Operation(mapping, path);
        Schema(mapping, path);
        var holder = JsonPointer.Of(path);
        foreach (var entry in mapping.Entries)
        {
            var key = Nodes.Text(entry.Key);
            var inner = Append(path, key);
            Spell(holder.Length + key.Length);
            Declared.Add(JsonPointer.Then(holder, key));
            var outer = readOnlyDepth;
            readOnlyDepth = IsReadOnlyProperty(entry.Value, path) ? inner.Count : outer;
            Entry(entry, key, path, inner);
            readOnlyDepth = outer;
        }
        ancestry.Remove(mapping);
    }

    /// <summary>
    /// A collection inside itself (a recursive anchor) or more nodes than the document's text can hold without aliases
    /// (an alias bomb): not readable.
    /// </summary>
    private void Enter(YamlNode collection)
    {
        budget -= Math.Max(1, Size(collection));
        if (budget < 0 || !ancestry.Add(collection))
        {
            throw new ContractNotReadableException(ContractNotReadableReason.Aliases);
        }
    }

    /// <summary>Counts a pointer before it is written: keys too long for the nesting they hold are refused, never spelt out.</summary>
    private void Spell(int length)
    {
        pointers -= length;
        if (pointers < 0)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.LongKeys);
        }
    }

    private static int Size(YamlNode collection) => collection is YamlMapping mapping ? mapping.Entries.Count : ((YamlSequence)collection).Items.Count;

    /// <summary>
    /// <c>post:</c> written twice in one path item would be outlined twice. An example's payload, which may legally repeat a
    /// key, is never walked, so never checked.
    /// </summary>
    private static void RequireUniqueKeys(YamlMapping mapping)
    {
        var keys = new HashSet<string>();
        if (mapping.Entries.Select(entry => Nodes.Scalar(entry.Key)).OfType<string>().Any(key => !keys.Add(key)))
        {
            throw new ContractNotReadableException(ContractNotReadableReason.DuplicateKey);
        }
    }

    /// <summary>
    /// What the security rules read of a schema (E1.18): it accepts any extra property, or a request takes it as a string
    /// without <c>maxLength</c>, <c>enum</c>, <c>const</c>, <c>format</c> nor <c>pattern</c>, or as an array without
    /// <c>maxItems</c>.
    /// </summary>
    private void Schema(YamlMapping mapping, List<string> path)
    {
        if (SiteOf(path) is not { } site)
        {
            return;
        }
        if (Nodes.Scalar(Nodes.Value(mapping, "additionalProperties")) == "true")
        {
            Mark(MarkKind.OpenSchema, Location.Of(site, mapping.Line));
        }
        if (Unbounded(mapping))
        {
            MarkInput(MarkKind.UnboundedSchema, Location.Of(site, mapping.Line), new InputPath(path, readOnlyDepth));
        }
    }

    /// <summary>A property only the API writes: a request that takes its owner sends neither it nor what it holds. Of a parameter or a body, <c>readOnly</c> says nothing.</summary>
    private bool IsReadOnlyProperty(YamlNode value, List<string> path) => path.Count > 0 && path[^1] == "properties" && readOnly.Hold(value);

    private static bool Unbounded(YamlMapping mapping)
    {
        var type = Nodes.Scalar(Nodes.Value(mapping, "type"));
        var text = type == "string" && Bounds.All(key => Nodes.Value(mapping, key) is null);
        var array = type == "array" && Nodes.Value(mapping, "maxItems") is null;
        return text || array;
    }

    /// <summary>
    /// The servers of the document (E1.18): one reached over plain <c>http://</c>, whatever its case, beyond the loopback host
    /// (a local development server never crosses a network), one without description.
    /// </summary>
    public void Servers()
    {
        var items = Nodes.Items(Nodes.Value(root, "servers"));
        foreach (var index in Enumerable.Range(0, items.Count))
        {
            Server(items[index], Location.Of(Site.Component("#/servers/" + index), items[index].Line));
        }
    }

    private void Server(YamlNode item, Location location)
    {
        var server = Nodes.Mapping(item);
        var url = server is null ? null : Nodes.Scalar(Nodes.Value(server, "url"))?.ToLowerInvariant();
        if (url is not null && url.StartsWith(PlainHttp, StringComparison.Ordinal) && !Loopback.Contains(Host(url)))
        {
            Mark(MarkKind.PlainHttpServer, location);
        }
        var description = server is null ? null : Nodes.Scalar(Nodes.Value(server, "description"));
        if (string.IsNullOrWhiteSpace(description))
        {
            Mark(MarkKind.UndescribedServer, location);
        }
    }

    /// <summary><c>localhost</c> of <c>http://localhost:8080/api</c>, <c>[::1]</c> of <c>http://[::1]/</c>.</summary>
    private static string Host(string url)
    {
        var authority = url[PlainHttp.Length..].Split(['/', '?', '#'], 2)[0];
        var host = authority[(authority.LastIndexOf('@') + 1)..];
        return host.StartsWith('[') ? host[..(host.IndexOf(']') + 1)] : host.Split(':', 2)[0];
    }

    private void Entry(KeyValuePair<YamlNode, YamlNode> entry, string key, List<string> path, List<string> inner)
    {
        if (IsExample(entry.Value, key, path))
        {
            return;
        }
        if (key == "$ref")
        {
            Referenced(entry, path);
            return;
        }
        if (key == "properties")
        {
            Properties(entry.Value, inner);
        }
        VisitNode(entry.Value, inner);
    }

    private void Referenced(KeyValuePair<YamlNode, YamlNode> entry, List<string> path)
    {
        if (SiteOf(path) is { } site)
        {
            var target = Nodes.Text(entry.Value);
            References.Add(new Reference(target, Location.Of(site, entry.Key.Line)));
            requests.Refer(new InputPath(path, readOnlyDepth), target);
        }
    }

    private void Properties(YamlNode node, List<string> path)
    {
        if (SiteOf(path) is { } site && Nodes.Mapping(node) is { } properties)
        {
            properties.Entries.ForEach(property => Property(property, site, path));
        }
    }

    private void Property(KeyValuePair<YamlNode, YamlNode> property, Site site, List<string> path)
    {
        if (Name(Nodes.Text(property.Key), site, property.Key) is { } name && !readOnly.Hold(property.Value))
        {
            inputs.Add((name, new InputPath(path, readOnlyDepth)));
        }
    }

    private void Parameter(YamlMapping mapping, List<string> path)
    {
        var place = Nodes.Scalar(Nodes.Value(mapping, "in"));
        var name = Nodes.Value(mapping, "name");
        if (place is null || string.Equals(place, "header", StringComparison.OrdinalIgnoreCase) || Nodes.Scalar(name) is null)
        {
            return;
        }
        if (SiteOf(path) is { } site && Name(Nodes.Text(name!), site, name!) is { } taken)
        {
            inputs.Add((taken, null));
        }
    }

    /// <summary>Keeps a name and answers it; none for a blank one.</summary>
    private PropertyName? Name(string spelling, Site site, YamlNode node)
    {
        if (string.IsNullOrWhiteSpace(spelling))
        {
            return null;
        }
        var name = new PropertyName(spelling, Location.Of(site, node.Line));
        Names.Add(name);
        return name;
    }

    private void Mark(MarkKind kind, Location location) => MarkInput(kind, location, null);

    /// <summary>Only the end of the walk tells whether a request reaches this path: the reference to it may come later.</summary>
    private void MarkInput(MarkKind kind, Location location, InputPath? path) => marks.Add((new ContractMark(kind, location), path));

    private void Operation(YamlMapping mapping, List<string> path)
    {
        if (path.Count != 3 || path[0] != "paths" || !Methods.Contains(path[2]))
        {
            return;
        }
        var site = OperationSite(path[1], path[2]);
        var responses = Nodes.Mapping(Nodes.Value(mapping, "responses"))?.Entries.Select(Response) ?? [];
        Operations.Add(new OperationOutline(
            Location.Of(site, KeyOf(path).Line),
            new OperationDeclaration(new DeclaredResponses([.. responses]), Traits(mapping, path))));
    }

    /// <summary>
    /// What the expected errors read of an operation, then what the security rules read of it (E1.18): no security
    /// requirement applies to it (its own <c>security</c>, else the document's; none, an empty list or an empty requirement
    /// <c>{}</c>), it declares itself open to anyone on purpose (its own <c>security</c> is empty, or holds the empty
    /// requirement <c>{}</c>, an optional sign-in), a path parameter of type integer, a
    /// method that changes state.
    /// </summary>
    private OperationTraits Traits(YamlMapping operation, List<string> path)
    {
        var own = Nodes.Value(operation, "security");
        var security = own ?? Nodes.Value(root, "security");
        var traits = Expecting(operation, path, security);
        if (Secured(security).Unsecured)
        {
            traits.Add(OperationTrait.Unsecured);
        }
        if (own is YamlSequence open && (open.Items.Count == 0 || open.Items.Any(item => item is YamlMapping { Entries.Count: 0 })))
        {
            traits.Add(OperationTrait.Public);
        }
        if (new[] { operation, PathItem(path[1]) }.Any(NumericIdentifier))
        {
            traits.Add(OperationTrait.NumericIdentifier);
        }
        if (ChangesState.Contains(path[2]))
        {
            traits.Add(OperationTrait.ChangesState);
        }
        return new OperationTraits(traits);
    }

    /// <summary>
    /// What the expected errors read of an operation (E1.9): its path names a parameter (<c>{siren}</c>), its request body
    /// has a schema with constraints, a security requirement applies to it (its own <c>security</c>, else the document's),
    /// and that requirement names scopes.
    /// </summary>
    private List<OperationTrait> Expecting(YamlMapping operation, List<string> path, YamlNode? security)
    {
        var traits = new List<OperationTrait>();
        if (path[1].Contains('{', StringComparison.Ordinal))
        {
            traits.Add(OperationTrait.IdentifiedResource);
        }
        if (bodies.Constrain(operation))
        {
            traits.Add(OperationTrait.ConstrainedBody);
        }
        var (unsecured, scoped) = Secured(security);
        if (!unsecured)
        {
            traits.Add(OperationTrait.Authenticated);
        }
        if (!unsecured && scoped)
        {
            traits.Add(OperationTrait.ScopedAuthorization);
        }
        return traits;
    }

    /// <summary>What a list of requirements asks, read once: every operation without its own asks the document's.</summary>
    private (bool Unsecured, bool Scoped) Secured(YamlNode? security)
    {
        if (security is null)
        {
            return (true, false);
        }
        if (!requirements.TryGetValue(security, out var asked))
        {
            asked = (Unsecured(security), Scoped(security));
            requirements.Add(security, asked);
        }
        return asked;
    }

    /// <summary>A requirement names scopes: <c>- oauth2: [read:claims]</c>.</summary>
    private static bool Scoped(YamlNode security) =>
        Nodes.Items(security).Select(Nodes.Mapping).OfType<YamlMapping>().Any(requirement => requirement.Entries.Any(scheme => Nodes.Items(scheme.Value).Count > 0));

    private static bool Unsecured(YamlNode security)
    {
        var items = Nodes.Items(security);
        return items.Count == 0 || items.Any(requirement => Nodes.Mapping(requirement) is not { } mapping || mapping.Entries.Count == 0);
    }

    private YamlMapping PathItem(string pathTemplate) =>
        Nodes.Mapping(Nodes.Value(Nodes.Mapping(Nodes.Value(root, "paths"))!, pathTemplate))!;

    private static bool NumericIdentifier(YamlMapping owner) =>
        Nodes.Items(Nodes.Value(owner, "parameters"))
            .Select(Nodes.Mapping)
            .OfType<YamlMapping>()
            .Where(parameter => Nodes.Scalar(Nodes.Value(parameter, "in")) == "path")
            .Select(parameter => Nodes.Mapping(Nodes.Value(parameter, "schema")))
            .OfType<YamlMapping>()
            .Any(schema => Nodes.Scalar(Nodes.Value(schema, "type")) == "integer");

    private YamlNode KeyOf(List<string> path) =>
        PathItem(path[1]).Entries.First(entry => Nodes.Text(entry.Key) == path[2]).Key;

    private static DeclaredResponse Response(KeyValuePair<YamlNode, YamlNode> entry)
    {
        var content = Nodes.Mapping(entry.Value) is { } response ? Nodes.Mapping(Nodes.Value(response, "content")) : null;
        var body = content is { Entries.Count: > 0 } ? Body(content) : ResponseBody.None;
        return new DeclaredResponse(Nodes.Text(entry.Key), body);
    }

    private static ResponseBody Body(YamlMapping content)
    {
        var exemplified = content.Entries
            .Select(media => Nodes.Mapping(media.Value))
            .OfType<YamlMapping>()
            .Any(media => Nodes.Value(media, "example") is not null || Nodes.Value(media, "examples") is not null);
        return exemplified ? ResponseBody.WithExample : ResponseBody.WithoutExample;
    }

    /// <summary>
    /// The site a node belongs to: the operation under <c>paths</c>, the first operation of its path for a path-level
    /// parameter, the component under <c>components</c>; none elsewhere.
    /// </summary>
    private Site? SiteOf(List<string> path)
    {
        if (path.Count >= 3 && path[0] == "paths" && Methods.Contains(path[2]))
        {
            return OperationSite(path[1], path[2]);
        }
        if (path.Count >= 3 && path[0] == "paths")
        {
            return FirstMethod(path[1]) is { } method ? OperationSite(path[1], method) : null;
        }
        return path.Count >= 3 && path[0] == "components" ? Site.Component(JsonPointer.Of(path.Take(3))) : null;
    }

    /// <summary>Looked for once per path: everything the path writes beside its operations asks for it.</summary>
    private string? FirstMethod(string pathTemplate)
    {
        if (!firstMethods.TryGetValue(pathTemplate, out var method))
        {
            var item = Nodes.Mapping(Nodes.Value(Nodes.Mapping(Nodes.Value(root, "paths"))!, pathTemplate));
            method = item?.Entries.Select(entry => Nodes.Text(entry.Key)).FirstOrDefault(Methods.Contains);
            firstMethods.Add(pathTemplate, method);
        }
        return method;
    }

    private static Site OperationSite(string pathTemplate, string method) =>
        Site.Operation(new OperationKey(method.ToUpperInvariant() + " " + pathTemplate));

    /// <summary>
    /// An example is data, never part of the contract's vocabulary nor of its structure: the <c>example</c> of a schema,
    /// parameter or media type, the list <c>examples</c> of a schema, the <c>value</c> of an Example object. A property named
    /// <c>example</c> or <c>examples</c> is not one.
    /// </summary>
    private static bool IsExample(YamlNode value, string key, List<string> path)
    {
        if (path.Count > 0 && path[^1] == "properties")
        {
            return false;
        }
        return key == "example"
            || (key == "examples" && value is YamlSequence)
            || (key == "value" && path.Count >= 2 && path[^2] == "examples");
    }

    private static List<string> Append(List<string> path, string key) => [.. path, key];
}
