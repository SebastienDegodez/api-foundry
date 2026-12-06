using System.Text.RegularExpressions;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// A contract is hostile input (§11 Isolation): this keeps the reader inside the document. It bounds the text (size, depth,
/// nodes, aliases), refuses a text that is not one OpenAPI 3.x document, refuses every reference that leaves the document
/// (a <c>$ref</c>, a discriminator mapping, a link's <c>operationRef</c>, an example's <c>externalValue</c>), and hands back
/// the document as plain YAML with its aliases and merge keys expanded. Every refusal is a
/// <see cref="ContractNotSupportedException"/>. Nothing here touches the file system or the network, and the OpenAPI reader
/// that reads the result is configured to resolve nothing outside it either: two barriers, each enough on its own.
/// </summary>
internal static partial class ContractGuard
{
    private const string Merge = "<<";

    private static readonly string[] SchemaReferences = ["$ref", "$dynamicRef", "$recursiveRef"];

    /// <summary>Keywords whose value is example data, never a reference.</summary>
    private static readonly HashSet<string> ExampleData = new(StringComparer.Ordinal) { "example", "default", "const", "enum" };

    /// <summary>Keywords whose mapping has names for keys, not keywords.</summary>
    private static readonly HashSet<string> NamedMaps = new(StringComparer.Ordinal)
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
        if (text.Length > ReadingLimits.Characters)
        {
            throw new RefusedException();
        }

        Measure(text);
        var stream = new YamlStream();
        using (var reader = new StringReader(text))
        {
            stream.Load(reader);
        }

        var root = stream.Documents.Count == 1 ? stream.Documents[0].RootNode as YamlMappingNode : null;
        if (root is null || !IsOpenApi3(root))
        {
            throw new RefusedException();
        }

        var budget = new Budget();
        var plain = (YamlMappingNode)Expanded(root, budget);
        Scan(plain, Role.Keywords, false);
        using var writer = new StringWriter();
        new YamlStream(new YamlDocument(plain)).Save(new Emitter(writer, EmitterSettings.Default.WithBestWidth(int.MaxValue)), false);
        return writer.ToString();
    }

    /// <summary>The events of the text, one by one, without building a tree: its depth, its nodes and its documents.</summary>
    private static void Measure(string text)
    {
        var parser = new Parser(new StringReader(text));
        var depth = 0;
        var events = 0;
        var documents = 0;
        while (parser.MoveNext())
        {
            events++;
            depth += parser.Current switch
            {
                MappingStart or SequenceStart => 1,
                MappingEnd or SequenceEnd => -1,
                _ => 0,
            };
            documents += parser.Current is DocumentStart ? 1 : 0;
            if (depth > ReadingLimits.Depth || events > ReadingLimits.ParsedNodes || documents > 1)
            {
                throw new RefusedException();
            }
        }
    }

    private static bool IsOpenApi3(YamlMappingNode root) =>
        root.Children.TryGetValue(new YamlScalarNode("openapi"), out var version)
        && version is YamlScalarNode { Value: { } number }
        && number.StartsWith("3.", StringComparison.Ordinal);

    /// <summary>A copy of the node with every alias and merge key expanded, counting what it builds.</summary>
    private static YamlNode Expanded(YamlNode node, Budget budget)
    {
        budget.Spend();
        return node switch
        {
            YamlMappingNode mapping => ExpandedMapping(mapping, budget),
            YamlSequenceNode sequence => ExpandedSequence(sequence, budget),
            YamlScalarNode scalar => new YamlScalarNode(scalar.Value) { Style = scalar.Style, Tag = scalar.Tag },
            _ => throw new RefusedException(),
        };
    }

    private static YamlSequenceNode ExpandedSequence(YamlSequenceNode sequence, Budget budget)
    {
        var copy = new YamlSequenceNode { Style = sequence.Style };
        foreach (var element in sequence.Children)
        {
            copy.Add(Expanded(element, budget));
        }

        return copy;
    }

    private static YamlMappingNode ExpandedMapping(YamlMappingNode mapping, Budget budget)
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
                Merged(copy, entry.Value, explicitKeys, budget);
                continue;
            }

            copy.Children[new YamlScalarNode(key.Value) { Style = key.Style }] = Expanded(entry.Value, budget);
        }

        return copy;
    }

    /// <summary>The entries a merge key brings: a mapping or a sequence of mappings, the earlier winning, an explicit key winning over all.</summary>
    private static void Merged(YamlMappingNode into, YamlNode merged, HashSet<string?> explicitKeys, Budget budget)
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
                into.Children[name] = Expanded(entry.Value, budget);
            }
        }
    }

    private static bool IsMerge(YamlScalarNode key) => key.Value == Merge && key.Style == ScalarStyle.Plain;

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
            throw new RefusedException();
        }
    }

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
        if (targets.Any(target => target is not YamlScalarNode { Value: { } text } || !(text.StartsWith('#') || SchemaName().IsMatch(text))))
        {
            throw new RefusedException();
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

    private sealed class RefusedException : Exception
    {
    }
}
