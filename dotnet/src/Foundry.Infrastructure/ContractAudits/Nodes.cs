namespace Foundry.Infrastructure.ContractAudits;

/// <summary>Reads of the YAML tree: a missing or mistyped node is none, never an error.</summary>
internal static class Nodes
{
    public static YamlNode? Value(YamlMapping mapping, string key) =>
        mapping.Entries.FirstOrDefault(entry => Text(entry.Key) == key && entry.Key is YamlScalar).Value;

    public static YamlMapping? Mapping(YamlNode? node) => node as YamlMapping;

    public static string? Scalar(YamlNode? node) => (node as YamlScalar)?.Value;

    public static string Text(YamlNode node) => Scalar(node) ?? string.Empty;

    public static IReadOnlyList<YamlNode> Items(YamlNode? node) => (node as YamlSequence)?.Items ?? [];
}
