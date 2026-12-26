using Foundry.Application.ClientGeneration;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The tree of a contract the person holds, in the one form Foundry and Kiota read alike: its YAML aliases and merge keys
/// expanded, written in block style, without a byte order mark. Kiota reads neither a merge key nor some of what YAML allows
/// between braces (<c>{ url: https://acme.test }</c>), and writes a client without its operations as if nothing were wrong. The
/// meaning is unchanged; comments and layout are not kept.
/// </summary>
internal sealed class HeldContractTree
{
    private const char ByteOrderMark = '\uFEFF';

    private static readonly EmitterSettings Settings = EmitterSettings.Default.WithBestWidth(int.MaxValue);

    private readonly YamlMappingNode root;

    private HeldContractTree(YamlMappingNode root)
    {
        this.root = root;
    }

    /// <summary>The tree of this text; refused with <see cref="HeldContractUnreadableException"/> when it is not one YAML mapping within the reading limits.</summary>
    public static HeldContractTree Of(string text)
    {
        var content = text.TrimStart(ByteOrderMark);
        if (!ContractGuard.IsWithinLimits(content))
        {
            throw new HeldContractUnreadableException();
        }
        try
        {
            var stream = BoundedYamlStream.Create();
            stream.Load(new StringReader(content));
            return stream.Documents is [{ RootNode: YamlMappingNode read }] && ContractGuard.WithoutAliases(read) is YamlMappingNode plain
                ? new HeldContractTree(plain)
                : throw new HeldContractUnreadableException();
        }
        catch (Exception unreadable) when (unreadable is YamlException or ArgumentException or InvalidOperationException)
        {
            throw new HeldContractUnreadableException();
        }
    }

    /// <summary>The text of the tree, every mapping and list in block style.</summary>
    public string Text()
    {
        Blocks(root);
        return Written(root);
    }

    /// <summary>The first server at the root of the contract, the one Kiota has the code call; none when it has none.</summary>
    public string? FirstServer() =>
        Member(root, "servers") is YamlSequenceNode { Children: [var first, ..] } ? (Member(first, "url") as YamlScalarNode)?.Value : null;

    /// <summary>
    /// The first reference that leaves the document and that Kiota would follow. An example kept elsewhere
    /// (<c>externalValue</c>) and a discriminator that names a schema of the contract (<c>com.acme.Dog</c>) are none.
    /// </summary>
    public string? ReferenceLeaving()
    {
        var followed = (YamlMappingNode)ContractGuard.WithoutAliases(root)!;
        RemoveNotFollowed(followed, SchemaNames());
        return ContractGuard.ReferenceLeaving(Written(followed));
    }

    private HashSet<string?> SchemaNames() =>
        Member(root, "components") is { } components && Member(components, "schemas") is YamlMappingNode schemas
            ? [.. schemas.Children.Keys.OfType<YamlScalarNode>().Select(name => name.Value)]
            : [];

    private static void RemoveNotFollowed(YamlNode node, HashSet<string?> schemas)
    {
        if (node is YamlMappingNode mapping)
        {
            if (Member(mapping, "externalValue") is YamlScalarNode)
            {
                mapping.Children.Remove(new YamlScalarNode("externalValue"));
            }
            if (Member(mapping, "discriminator") is { } discriminator && Member(discriminator, "mapping") is YamlMappingNode named)
            {
                named.Children.Where(entry => entry.Value is YamlScalarNode schema && schemas.Contains(schema.Value))
                    .Select(entry => entry.Key).ToList().ForEach(key => named.Children.Remove(key));
            }
        }
        Children(node).ForEach(child => RemoveNotFollowed(child, schemas));
    }

    private static void Blocks(YamlNode node)
    {
        if (node is YamlMappingNode mapping)
        {
            mapping.Style = MappingStyle.Block;
        }
        if (node is YamlSequenceNode sequence)
        {
            sequence.Style = SequenceStyle.Block;
        }
        Children(node).ForEach(Blocks);
    }

    private static List<YamlNode> Children(YamlNode node) => node switch
    {
        YamlMappingNode mapping => [.. mapping.Children.Values],
        YamlSequenceNode sequence => [.. sequence.Children],
        _ => [],
    };

    private static string Written(YamlMappingNode tree)
    {
        using var writer = new StringWriter();
        new YamlStream(new YamlDocument(tree)).Save(new Emitter(writer, Settings), false);
        return writer.ToString();
    }

    private static YamlNode? Member(YamlNode node, string name) =>
        node is YamlMappingNode mapping && mapping.Children.TryGetValue(new YamlScalarNode(name), out var value) ? value : null;
}
