using Foundry.Application.Design.Published;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// A contract is hostile input (§11 Isolation): this keeps the reader inside the document. It bounds the text (size, depth,
/// nodes, aliases), refuses a text that is not one OpenAPI 3.x document, refuses every reference that leaves the document
/// (a <c>$ref</c>, a discriminator mapping, a link's <c>operationRef</c>, an example's <c>externalValue</c>), and hands back
/// the document as plain YAML with its aliases and merge keys expanded, and its objects open by
/// <c>additionalProperties: true</c> spelled so the reader tells them apart (<see cref="OpenObjects"/>), and an unquoted text
/// the reader cannot read between braces or brackets quoted, and a value left empty written <c>null</c>. Every refusal is a
/// <see cref="ContractNotSupportedException"/>. Nothing here touches the file system or the network, and the OpenAPI reader
/// that reads the result is configured to resolve nothing outside it either: two barriers, each enough on its own.
/// </summary>
internal static partial class ContractGuard
{
    private const string Merge = "<<";

    private static readonly string[] SchemaReferences = ["$ref", "$dynamicRef", "$recursiveRef"];

    /// <summary>Keywords whose value is example data, never a reference.</summary>
    internal static readonly HashSet<string> ExampleData = new(StringComparer.Ordinal) { "example", "default", "const", "enum" };

    /// <summary>Keywords whose mapping has names for keys, not keywords.</summary>
    internal static readonly HashSet<string> NamedMaps = new(StringComparer.Ordinal)
    {
        "properties", "patternProperties", "dependentSchemas", "$defs", "definitions", "schemas", "content", "parameters",
        "headers", "responses", "paths", "callbacks", "links", "encoding", "requestBodies", "securitySchemes", "pathItems",
        "webhooks", "variables", "scopes", "mapping", "examples",
    };

    /// <summary>The document as plain YAML; a refusal when it is hostile, unreadable or not OpenAPI 3.x.</summary>
    internal static string Guarded(ContractDocument document)
    {
        try
        {
            return Guard(document.Content);
        }
        catch (Exception unreadable) when (unreadable is YamlException or ArgumentException or InvalidOperationException or InvalidCastException)
        {
            throw new ContractNotSupportedException(document.Name);
        }
        catch (RefusedException)
        {
            throw new ContractNotSupportedException(document.Name);
        }
    }

    private static string Guard(string text)
    {
        var (plain, rewritten) = Plain(text, IsOpenApi3);
        Scan(plain, Role.Keywords, false);
        RefusePointerChains(plain);
        var spelled = OpenObjects.Spelled(plain);
        return rewritten || spelled ? Written(plain) : text;
    }

    /// <summary>
    /// The document of an AsyncAPI 2.x or 3.x contract as plain YAML, within the same limits; none when it is hostile,
    /// unreadable or another sort of document. Its references are read by the one who walks it, which opens no other document.
    /// </summary>
    internal static string? GuardedEvents(string text)
    {
        try
        {
            var (plain, rewritten) = Plain(text, IsAsyncApi);
            RefusePointerChains(plain);
            return rewritten ? Written(plain) : text;
        }
        catch (Exception unreadable) when (unreadable is RefusedException or YamlException or ArgumentException or InvalidOperationException or InvalidCastException)
        {
            return null;
        }
    }

    /// <summary>
    /// The root of the one document of the text, its aliases and merge keys expanded, and whether the text has to be written
    /// again from it: it held some, or an unquoted text only a YAML 1.2 reader reads, or a value left empty. A text that names no anchor, alias or
    /// merge key gives its tree as it is, without a copy.
    /// </summary>
    private static (YamlMappingNode Root, bool Rewritten) Plain(string text, Predicate<YamlMappingNode> isExpected)
    {
        if (text.Length > ReadingLimits.Characters)
        {
            throw new RefusedException();
        }

        var stream = BoundedYamlStream.Create();
        var measured = new Measured(new Parser(new StringReader(text)));
        stream.Load(measured);

        var root = stream.Documents.Count == 1 ? stream.Documents[0].RootNode as YamlMappingNode : null;
        if (root is null || !isExpected(root))
        {
            throw new RefusedException();
        }

        return (measured.Repeats ? (YamlMappingNode)Expanded(root, new Budget(), 0) : root, measured.Repeats || measured.QuotesNeeded || measured.HoldsEmptyValues);
    }

    private static string Written(YamlMappingNode plain)
    {
        using var writer = new StringWriter();
        new YamlStream(new YamlDocument(plain)).Save(new Emitter(writer, EmitterSettings.Default.WithBestWidth(int.MaxValue)), false);
        return writer.ToString();
    }

    /// <summary>
    /// The reference that leaves the document and for which the guard refuses it (a <c>$ref</c> to a URL or a file, an
    /// example's <c>externalValue</c>); <see langword="null"/> when the guard lets it through or refuses it for another reason.
    /// </summary>
    internal static string? ReferenceLeaving(string text)
    {
        try
        {
            Guard(text);
            return null;
        }
        catch (RefusedException refused)
        {
            return refused.Reference;
        }
        catch (Exception unreadable) when (unreadable is YamlException or ArgumentException or InvalidOperationException or InvalidCastException)
        {
            return null;
        }
    }

    /// <summary>Whether the text is within the limits of size, depth, nodes and documents, measured on the parser's events: no tree is built.</summary>
    internal static bool IsWithinLimits(string text)
    {
        try
        {
            if (text.Length > ReadingLimits.Characters)
            {
                return false;
            }

            Measure(text);
            return true;
        }
        catch (Exception refused) when (refused is RefusedException or YamlException)
        {
            return false;
        }
    }

    /// <summary>The events of the text, one by one, without building a tree: its depth, its nodes and its documents.</summary>
    private static void Measure(string text)
    {
        var parser = new Measured(new Parser(new StringReader(text)));
        while (parser.MoveNext())
        {
        }
    }

    /// <summary>
    /// A parser that measures the events as it hands them on, so the text is read once: a text beyond the limits is refused
    /// at the event that crosses them, before the tree that would hold it grows any further.
    /// </summary>
    private sealed class Measured(IParser inner) : IParser
    {
        private int depth;
        private int events;
        private int documents;
        private int nodes;
        private int flowDepth;

        /// <summary>Whether the text names an anchor or an alias, or holds a merge key: what has to be expanded before the OpenAPI reader sees it.</summary>
        internal bool Repeats { get; private set; }

        /// <summary>
        /// Whether an unquoted text between braces or brackets holds a <c>:</c> or a <c>?</c> (<c>{url: https://a.test}</c>): valid
        /// in YAML 1.2, refused by the parser of the OpenAPI reader. Written again, the text is quoted.
        /// </summary>
        internal bool QuotesNeeded { get; private set; }

        /// <summary>
        /// Whether the text leaves a value empty (<c>a:</c>): null in YAML, an empty text for the OpenAPI reader. It is handed on, and
        /// written again, as <c>null</c>.
        /// </summary>
        internal bool HoldsEmptyValues { get; private set; }

        public ParsingEvent? Current { get; private set; }

        public bool MoveNext()
        {
            if (!inner.MoveNext())
            {
                return false;
            }

            Current = inner.Current is Scalar { Value: "", Style: ScalarStyle.Plain, Tag.IsEmpty: true } empty
                ? new Scalar(empty.Anchor, empty.Tag, "null", ScalarStyle.Plain, true, false, empty.Start, empty.End)
                : inner.Current;
            HoldsEmptyValues |= !ReferenceEquals(Current, inner.Current);
            events++;
            depth += inner.Current switch
            {
                MappingStart or SequenceStart => 1,
                MappingEnd or SequenceEnd => -1,
                _ => 0,
            };
            flowDepth += inner.Current switch
            {
                MappingStart { Style: MappingStyle.Flow } or SequenceStart { Style: SequenceStyle.Flow } => 1,
                MappingStart or SequenceStart when flowDepth > 0 => 1,
                MappingEnd or SequenceEnd when flowDepth > 0 => -1,
                _ => 0,
            };
            QuotesNeeded |= flowDepth > 0 && inner.Current is Scalar { Style: ScalarStyle.Plain } text && text.Value.AsSpan().ContainsAny(':', '?');
            documents += inner.Current is DocumentStart ? 1 : 0;
            Repeats |= inner.Current switch
            {
                AnchorAlias => true,
                NodeEvent { Anchor.IsEmpty: false } => true,
                Scalar { Value: Merge, Style: ScalarStyle.Plain } => true,
                _ => false,
            };
            nodes += inner.Current is Scalar or MappingStart or SequenceStart or AnchorAlias ? 1 : 0;
            if (depth > ReadingLimits.Depth || nodes > ReadingLimits.ExpandedNodes || events > ReadingLimits.ParsedNodes || documents > 1)
            {
                throw new RefusedException();
            }

            return true;
        }
    }

    private static bool IsOpenApi3(YamlMappingNode root) => Version(root, "openapi")?.StartsWith("3.", StringComparison.Ordinal) is true;

    private static bool IsAsyncApi(YamlMappingNode root) =>
        Version(root, "asyncapi") is { } version && (version.StartsWith("2.", StringComparison.Ordinal) || version.StartsWith("3.", StringComparison.Ordinal));

    private static string? Version(YamlMappingNode root, string sort) =>
        root.Children.TryGetValue(new YamlScalarNode(sort), out var version) ? (version as YamlScalarNode)?.Value : null;

    /// <summary>A copy of the node with every alias and merge key expanded; <see langword="null"/> when the copy is over the reading limits.</summary>
    internal static YamlNode? WithoutAliases(YamlNode node)
    {
        try
        {
            return Expanded(node, new Budget(), 0);
        }
        catch (RefusedException)
        {
            return null;
        }
    }

    /// <summary>A copy of the node with every alias and merge key expanded, counting what it builds.</summary>
    private static YamlNode Expanded(YamlNode node, Budget budget, int depth)
    {
        budget.Spend();
        if (depth > ReadingLimits.Depth)
        {
            throw new RefusedException();
        }

        return node switch
        {
            YamlMappingNode mapping => ExpandedMapping(mapping, budget, depth),
            YamlSequenceNode sequence => ExpandedSequence(sequence, budget, depth),
            YamlScalarNode scalar => new YamlScalarNode(scalar.Value) { Style = scalar.Style, Tag = scalar.Tag },
            _ => throw new RefusedException(),
        };
    }

    private static YamlSequenceNode ExpandedSequence(YamlSequenceNode sequence, Budget budget, int depth)
    {
        var copy = new YamlSequenceNode { Style = sequence.Style };
        foreach (var element in sequence.Children)
        {
            copy.Add(Expanded(element, budget, depth + 1));
        }

        return copy;
    }

    private static YamlMappingNode ExpandedMapping(YamlMappingNode mapping, Budget budget, int depth)
    {
        var explicitKeys = mapping.Children.Keys.OfType<YamlScalarNode>().Where(key => !IsMerge(key)).Select(key => key.Value).ToHashSet();
        var copy = new YamlMappingNode { Style = mapping.Style };
        foreach (var entry in mapping.Children)
        {
            if (entry.Key is not YamlScalarNode key)
            {
                throw new RefusedException();
            }

            if (IsMerge(key))
            {
                Merged(copy, entry.Value, explicitKeys, budget, depth);
                continue;
            }

            copy.Children[new YamlScalarNode(key.Value) { Style = key.Style }] = Expanded(entry.Value, budget, depth + 1);
        }

        return copy;
    }

    /// <summary>The entries a merge key brings: a mapping or a sequence of mappings, the earlier winning, an explicit key winning over all.</summary>
    private static void Merged(YamlMappingNode into, YamlNode merged, HashSet<string?> explicitKeys, Budget budget, int depth)
    {
        var sources = merged switch
        {
            YamlMappingNode single => [single],
            YamlSequenceNode many => many.Children.OfType<YamlMappingNode>().ToList(),
            _ => throw new RefusedException(),
        };
        foreach (var entry in sources.SelectMany(source => source.Children))
        {
            var key = entry.Key as YamlScalarNode ?? throw new RefusedException();
            var name = new YamlScalarNode(key.Value) { Style = key.Style };
            if (!explicitKeys.Contains(key.Value) && !into.Children.ContainsKey(name))
            {
                into.Children[name] = Expanded(entry.Value, budget, depth + 1);
            }
        }
    }

    private static bool IsMerge(YamlScalarNode key) => key.Value == Merge && key.Style == ScalarStyle.Plain;

    /// <summary>The links of a chain of references, each target being only a reference, that the reader follows (the library is quadratic in them).</summary>
    private const int LongestReferenceChain = 8;

    /// <summary>Refuses a local <c>$ref</c> whose target holds one too, and that target's, , and so on beyond a short chain (or in a loop).</summary>
    private static void RefusePointerChains(YamlMappingNode root)
    {
        var pending = new Stack<YamlNode>();
        var verified = new HashSet<string>(StringComparer.Ordinal);
        var names = new Dictionary<YamlMappingNode, Dictionary<string, YamlNode>>(ReferenceEqualityComparer.Instance);
        pending.Push(root);
        while (pending.Count > 0)
        {
            var node = pending.Pop();
            if (node is YamlMappingNode mapping)
            {
                RefuseLongChain(root, mapping, verified, names);
                mapping.Children.Values.ToList().ForEach(pending.Push);
            }
            else if (node is YamlSequenceNode sequence)
            {
                sequence.Children.ToList().ForEach(pending.Push);
            }
        }
    }

    /// <summary>
    /// The links a chain has depend only on the pointer it starts with, so a pointer whose chain was followed once is not
    /// followed again however many references name it.
    /// </summary>
    private static void RefuseLongChain(YamlMappingNode root, YamlMappingNode start, HashSet<string> verified, Dictionary<YamlMappingNode, Dictionary<string, YamlNode>> names)
    {
        if (BareReference(start) is not { } first || !verified.Add(first))
        {
            return;
        }

        var current = start;
        for (var links = 0; BareReference(current) is { } pointer; links++)
        {
            if (links > LongestReferenceChain)
            {
                throw new RefusedException();
            }

            if (Target(root, pointer, names) is not YamlMappingNode next)
            {
                return;
            }

            current = next;
        }
    }

    /// <summary>The local pointer a mapping holds as <c>$ref</c>, whatever else it holds (3.1 lets a reference carry siblings).</summary>
    private static string? BareReference(YamlMappingNode node) =>
        node.Children.FirstOrDefault(entry => entry.Key is YamlScalarNode { Value: "$ref" }).Value is YamlScalarNode { Value: { } pointer }
        && pointer.StartsWith("#/", StringComparison.Ordinal)
            ? pointer
            : null;

    /// <summary>The node a local JSON pointer names; none when it names nothing.</summary>
    private static YamlNode? Target(YamlMappingNode root, string pointer, Dictionary<YamlMappingNode, Dictionary<string, YamlNode>> names)
    {
        YamlNode? node = root;
        foreach (var token in pointer[2..].Split('/').Select(token => Uri.UnescapeDataString(token).Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal)))
        {
            node = node switch
            {
                YamlMappingNode mapping when Named(mapping, names).TryGetValue(token, out var child) => child,
                YamlSequenceNode sequence when int.TryParse(token, out var index) && index >= 0 && index < sequence.Children.Count => sequence.Children[index],
                _ => null,
            };
            if (node is null)
            {
                return null;
            }
        }

        return node;
    }

    /// <summary>
    /// The children of a mapping by the text of their keys, whatever tag a key carries (the OpenAPI reader reads
    /// <c>!!str $ref</c> as <c>$ref</c>, and the tree's own equality tells them apart); built once per mapping looked into.
    /// </summary>
    private static Dictionary<string, YamlNode> Named(YamlMappingNode mapping, Dictionary<YamlMappingNode, Dictionary<string, YamlNode>> names)
    {
        if (!names.TryGetValue(mapping, out var byText))
        {
            byText = new Dictionary<string, YamlNode>(StringComparer.Ordinal);
            foreach (var entry in mapping.Children)
            {
                if (entry.Key is YamlScalarNode { Value: { } text })
                {
                    byText.TryAdd(text, entry.Value);
                }
            }

            names[mapping] = byText;
        }

        return byText;
    }

    private enum Role
    {
        Keywords,
        Names,
    }

    /// <summary>Refuses the first reference that leaves the document; example data and the names of a map are not read as keywords.</summary>
    private static void Scan(YamlNode node, Role role, bool underCallbacks)
    {
        if (node is YamlSequenceNode sequence)
        {
            sequence.Children.ToList().ForEach(element => Scan(element, Role.Keywords, underCallbacks));
            return;
        }

        if (node is not YamlMappingNode mapping)
        {
            return;
        }

        foreach (var entry in mapping.Children)
        {
            var key = ((YamlScalarNode)entry.Key).Value ?? string.Empty;
            if (role == Role.Names)
            {
                Scan(entry.Value, Role.Keywords, underCallbacks);
            }
            else
            {
                ScanKeyword(key, entry.Value, underCallbacks);
            }
        }
    }

    private static void ScanKeyword(string key, YamlNode value, bool underCallbacks)
    {
        if (SchemaReferences.Contains(key) || key is "operationRef" or "externalValue")
        {
            Require(value, key == "externalValue");
            return;
        }

        if (ExampleData.Contains(key) && !underCallbacks)
        {
            return;
        }

        if (key == "examples" && !underCallbacks)
        {
            ScanExamples(value);
            return;
        }

        if (key == "discriminator")
        {
            ScanDiscriminator(value);
            return;
        }

        var named = value is YamlMappingNode && NamedMaps.Contains(key);
        Scan(value, named ? Role.Names : Role.Keywords, underCallbacks || key == "callbacks");
    }

    /// <summary>A reference is a text that starts inside the document; an externalValue always leaves it.</summary>
    private static void Require(YamlNode value, bool alwaysLeaves)
    {
        if (alwaysLeaves || value is not YamlScalarNode { Value: { } reference } || !reference.StartsWith('#'))
        {
            throw new RefusedException(Leaving(value));
        }
    }

    /// <summary>The reference a refused value names: a text that does not start inside the document; nothing for any other value.</summary>
    private static string? Leaving(YamlNode value) =>
        value is YamlScalarNode { Value: { } reference } && !reference.StartsWith('#') ? reference : null;

    /// <summary>A schema's examples list is data; a media type's named examples are objects whose value is data.</summary>
    private static void ScanExamples(YamlNode value)
    {
        if (value is not YamlMappingNode named)
        {
            return;
        }

        foreach (var example in named.Children.Values.OfType<YamlMappingNode>())
        {
            foreach (var member in example.Children.Where(member => ((YamlScalarNode)member.Key).Value != "value"))
            {
                ScanKeyword(((YamlScalarNode)member.Key).Value ?? string.Empty, member.Value, false);
            }
        }
    }

    /// <summary>A discriminator maps to a schema of the document: by pointer or by name, never by path, URL or file.</summary>
    private static void ScanDiscriminator(YamlNode value)
    {
        var mapping = (value as YamlMappingNode)?.Children
            .FirstOrDefault(entry => ((YamlScalarNode)entry.Key).Value == "mapping").Value as YamlMappingNode;
        var targets = mapping?.Children.Values ?? [];
        var leaving = targets.FirstOrDefault(target => target is not YamlScalarNode { Value: { } text } || !(text.StartsWith('#') || SchemaName().IsMatch(text)));
        if (leaving is not null)
        {
            throw new RefusedException(Leaving(leaving));
        }
    }

    [GeneratedRegex(@"^[^/:.\\]+$")]
    private static partial Regex SchemaName();

    private sealed class Budget
    {
        private int spent;

        internal void Spend()
        {
            if (++spent > ReadingLimits.ExpandedNodes)
            {
                throw new RefusedException();
            }
        }
    }

    /// <summary>A refusal of the guard; for a reference that leaves the document, that reference.</summary>
    private sealed class RefusedException(string? reference = null) : Exception
    {
        internal string? Reference { get; } = reference;
    }
}
