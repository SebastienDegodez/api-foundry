using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Contracts;

/// <summary>Reads of a YAML tree that never throw: what is not there, or not of the expected kind, is empty.</summary>
internal static class YamlNodes
{
    public static YamlNode? Child(YamlNode? node, string key) =>
        node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var child) ? child : null;

    public static YamlNode? Path(YamlNode? node, params string[] keys) => keys.Aggregate(node, Child);

    public static string? Text(YamlNode? node) => (node as YamlScalarNode)?.Value;

    public static string? Text(YamlNode? node, string key) => Text(Child(node, key));

    public static bool IsTrue(YamlNode? node) => string.Equals(Text(node), "true", StringComparison.OrdinalIgnoreCase);

    public static IEnumerable<KeyValuePair<string, YamlNode>> Entries(YamlNode? node) =>
        node is YamlMappingNode map
            ? map.Children.Where(entry => entry.Key is YamlScalarNode).Select(entry => KeyValuePair.Create(Text(entry.Key)!, entry.Value))
            : [];

    public static IEnumerable<YamlNode> Items(YamlNode? node) => node is YamlSequenceNode sequence ? sequence.Children : [];
}
