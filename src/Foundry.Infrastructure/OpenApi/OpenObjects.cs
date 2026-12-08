using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// The OpenAPI library reads <c>additionalProperties: true</c> as it reads a schema that does not write it: this spells
/// every <c>true</c> of that keyword as the empty schema <c>{}</c>, which means the same in JSON Schema and which the
/// library keeps, so that an object open by its contract is told from one that says nothing. Example data and the names
/// of a map are not read as keywords, and an extension is left as it is.
/// </summary>
internal static class OpenObjects
{
    private const string Keyword = "additionalProperties";
    private const string Examples = "examples";
    private const string Extension = "x-";

    /// <summary>Spells each <c>additionalProperties: true</c> of the tree as <c>{}</c>, in place; whether it spelled one.</summary>
    internal static bool Spelled(YamlNode root) => Walk(root, false);

    private static bool Walk(YamlNode node, bool names)
    {
        if (node is YamlSequenceNode sequence)
        {
            return sequence.Children.Aggregate(false, (spelled, element) => Walk(element, false) | spelled);
        }

        if (node is not YamlMappingNode mapping)
        {
            return false;
        }

        var spelled = false;
        foreach (var entry in mapping.Children.ToList())
        {
            spelled |= names ? Walk(entry.Value, false) : Keyworded(mapping, (YamlScalarNode)entry.Key, entry.Value);
        }

        return spelled;
    }

    private static bool Keyworded(YamlMappingNode mapping, YamlScalarNode keyNode, YamlNode value)
    {
        var key = keyNode.Value ?? string.Empty;
        if (key == Keyword && value is YamlScalarNode { Value: { } admitted } && bool.TryParse(admitted, out var open) && open)
        {
            mapping.Children[keyNode] = new YamlMappingNode();
            return true;
        }

        if (ContractGuard.ExampleData.Contains(key) || key == Examples || key.StartsWith(Extension, StringComparison.Ordinal))
        {
            return false;
        }

        return Walk(value, value is YamlMappingNode && ContractGuard.NamedMaps.Contains(key));
    }
}
