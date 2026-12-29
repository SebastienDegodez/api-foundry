using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>The nodes of a contract read as YAML: the member of a mapping, and what a local reference names.</summary>
internal static class ContractNodes
{
    public static YamlNode? Member(YamlMappingNode? node, string name) =>
        node is not null && node.Children.TryGetValue(new YamlScalarNode(name), out var value) ? value : null;

    /// <summary>The node this reference names (<c>#/components/schemas/Refund</c>); none when it is not of this contract.</summary>
    public static YamlNode? Referred(YamlMappingNode root, string reference)
    {
        if (!reference.StartsWith("#/", StringComparison.Ordinal))
        {
            return null;
        }

        YamlNode? found = root;
        foreach (var name in reference[2..].Split('/'))
        {
            found = Member(found as YamlMappingNode, name.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal));
        }

        return found;
    }
}
