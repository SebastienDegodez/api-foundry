using System.Text.RegularExpressions;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// An OpenAPI text is hostile input (§11 Isolation): a <c>$ref</c> (or a <c>discriminator.mapping</c> value) that leaves the
/// document is never followed. The Java adapter scans the text before swagger-parser resolves it and gives swagger-parser a
/// copy kept inside itself. Here nothing resolves a reference outside the tree the reader holds (no loader, no HTTP client,
/// no file access exists in this reader), so the scan is the one barrier: a document with a reference that leaves it is
/// refused, with the message naming the reference. The scan is fail-closed: it reads everything but the example data of a
/// schema, media type, parameter or header (<c>example</c>, <c>default</c>, a schema's <c>examples</c> list, the
/// <c>value</c> of a named example), and nothing under <c>callbacks</c> is example data. Port of the Java
/// <c>LocalOpenApi</c>.
/// </summary>
public static partial class LocalOpenApi
{
    internal const string External = "external $ref not followed: ";
    private const int LongestReference = 200;
    private const string Reference = "$ref";
    private const string Internal = "#";
    private const string Unreadable = "(unreadable document)";
    private const string Item = "[]";
    private const string Examples = "examples";
    private const string Value = "value";
    private const string Callbacks = "callbacks";
    private const string Mapping = "mapping";
    private const string Discriminator = "discriminator";

    private static readonly HashSet<string> ExampleData = ["example", "default"];

    /// <summary>Keys whose value is a schema.</summary>
    private static readonly HashSet<string> SchemaKeys =
    [
        "schema", "items", "additionalProperties", "not", "contains", "propertyNames", "if", "then", "else", "unevaluatedItems", "unevaluatedProperties",
    ];

    /// <summary>Maps whose entries are schemas.</summary>
    private static readonly HashSet<string> SchemaMaps = ["properties", "patternProperties", "dependentSchemas", "$defs", "definitions", "schemas"];

    /// <summary>Lists whose items are schemas.</summary>
    private static readonly HashSet<string> SchemaLists = ["allOf", "oneOf", "anyOf", "prefixItems"];

    /// <summary>Maps whose keys are names, not keywords.</summary>
    private static readonly HashSet<string> NamedMaps =
    [
        "properties", "patternProperties", "dependentSchemas", "$defs", "definitions", "schemas", "content", "parameters", "headers", "examples",
        "responses", "paths", "callbacks", "links", "encoding", "requestBodies", "securitySchemes", "pathItems", "webhooks", "variables", "scopes", "mapping",
    ];

    /// <summary>Maps (or lists) whose entries are media types, parameters or headers.</summary>
    private static readonly HashSet<string> HoldersOfExamples = ["content", "parameters", "headers"];

    /// <summary>
    /// The first <c>$ref</c> of the contract that is not internal, if any, cut to 200 characters; none when the text is no
    /// YAML (swagger-parser then reads no contract either).
    /// </summary>
    public static string? ExternalReference(string content)
    {
        var reference = Leaving(content);
        return reference is null || reference == Unreadable
            ? null
            : reference[..Math.Min(LongestReference, reference.Length)];
    }

    /// <summary>
    /// The refusal message of a text swagger-parser must not resolve, none when it may: the first reference that leaves the
    /// text, or <c>(unreadable document)</c> when the text is no YAML, holds a key twice or several documents.
    /// </summary>
    internal static string? Refusal(string content) => Leaving(content) is { } reference ? External + reference : null;

    /// <summary>The tree of the text swagger-parser would build; none when unreadable (or a key is written twice, or there is no document).</summary>
    internal static Doc? Tree(string content)
    {
        try
        {
            return SnakeYamlDocs.Load(content) is { DuplicateKeys: false } loaded ? loaded.Root : null;
        }
        catch (DocUnreadableException)
        {
            return null;
        }
    }

    private static string? Leaving(string content) => Leaving(Tree(content));

    /// <summary>The refusal message of a tree (or of none): the first reference that leaves it, <c>(unreadable document)</c> for none.</summary>
    internal static string? Refusal(Doc? root) => Leaving(root) is { } reference ? External + reference : null;

    private static string? Leaving(Doc? root)
    {
        if (root is null)
        {
            return Unreadable;
        }

        var visits = new Stack<Visit>();
        visits.Push(Visit.Root(root));
        while (visits.Count > 0)
        {
            var visit = visits.Pop();
            if (Leaving(visit) is { } leaving)
            {
                return leaving;
            }

            foreach (var field in visit.Node.Fields)
            {
                var child = visit.Child(field.Value, field.Key);
                if (!ExampleDataOf(child))
                {
                    visits.Push(child);
                }
            }

            if (visit.Node.IsArray)
            {
                foreach (var element in visit.Node.Items)
                {
                    visits.Push(visit.Child(element, Item));
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The reference of this node that leaves the text: its <c>$ref</c> not internal, or a value of a discriminator mapping
    /// neither internal nor a schema's name.
    /// </summary>
    private static string? Leaving(Visit visit)
    {
        var reference = visit.Node.Get(Reference);
        if (reference is not null && !IsInternal(reference))
        {
            return reference.IsText ? reference.TextValue : reference.Json();
        }

        if (!visit.Under(Discriminator, Mapping))
        {
            return null;
        }

        var mapped = visit.Node.IsObject
            ? visit.Node.Fields.Select(field => field.Value)
            : visit.Node.Items;
        return mapped.Select(value => value.IsText ? value.TextValue! : value.Json())
            .FirstOrDefault(value => !value.StartsWith(Internal, StringComparison.Ordinal) && !SchemaName().IsMatch(value));
    }

    /// <summary>
    /// Example data swagger-parser keeps as written: <c>example</c> or <c>default</c> of a schema, a media type, a parameter
    /// or a header; a schema's <c>examples</c> list; the <c>value</c> of a named example. Never under <c>callbacks</c>.
    /// </summary>
    private static bool ExampleDataOf(Visit child)
    {
        if (child.Callback || child.Entry)
        {
            return false;
        }

        var key = child.Key(0);
        if (ExampleData.Contains(key))
        {
            return HoldsExamples(child);
        }

        if (key == Examples)
        {
            return child.Node.IsArray;
        }

        return key == Value && child.HolderEntry && child.Key(2) == Examples;
    }

    private static bool HoldsExamples(Visit child)
    {
        var holder = child.Key(1);
        var outer = child.Key(2);
        return (!child.HolderEntry && SchemaKeys.Contains(holder))
            || (child.HolderEntry && (SchemaMaps.Contains(outer) || HoldersOfExamples.Contains(outer)))
            || (holder == Item && (SchemaLists.Contains(outer) || HoldersOfExamples.Contains(outer)));
    }

    private static bool IsInternal(Doc reference) => reference.IsText && reference.TextValue!.StartsWith(Internal, StringComparison.Ordinal);

    /// <summary>A schema's name a discriminator maps to: no path, no scheme, no file.</summary>
    [GeneratedRegex(@"\A[^/:.\\]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex SchemaName();

    /// <summary>A node, the keys leading to it (its own last), whether it lies under callbacks, and its roles.</summary>
    private sealed record Visit(Doc Node, IReadOnlyList<string> Path, bool Callback, bool Names, bool Entry, bool HolderEntry)
    {
        public static Visit Root(Doc document) => new(document, [], false, false, false, false);

        public Visit Child(Doc value, string key) =>
            new(value, [.. Path, key], Callback || key == Callbacks, !Names && value.IsObject && NamedMaps.Contains(key), Names, Entry);

        /// <summary>The key <paramref name="back"/> steps up from this node: 0 is its own.</summary>
        public string Key(int back) => back < Path.Count ? Path[Path.Count - 1 - back] : string.Empty;

        public bool Under(string first, string last) => Key(0) == last && Key(1) == first;
    }
}
