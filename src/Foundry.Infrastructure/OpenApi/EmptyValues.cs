using Foundry.Infrastructure.Yaml;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// A value left empty (<c>a:</c>) is null in YAML, and an empty text for the OpenAPI library: this writes <c>null</c> in its place, in
/// the data of a contract alone, its examples and the values its schemas name (<c>default</c>, <c>const</c>, <c>enum</c>). The keys, and
/// the keywords left empty, stay as they are; an extension and the variables of a server, always texts, too.
/// </summary>
internal static class EmptyValues
{
    private const string Examples = "examples";
    private const string ExampleValue = "value";
    private const string ServerVariables = "variables";
    private const string Extension = "x-";

    /// <summary>Writes the values left empty in the data of the tree, in place; whether it wrote one.</summary>
    internal static bool Filled(YamlNode root) => Walk(root, false);

    private static bool Walk(YamlNode node, bool names) => node switch
    {
        YamlSequenceNode sequence => Any(sequence.Children, element => Walk(element, false)),
        YamlMappingNode mapping => Any(mapping.Children, entry => names ? Walk(entry.Value, false) : Keyworded(((YamlScalarNode)entry.Key).Value ?? string.Empty, entry.Value)),
        _ => false,
    };

    private static bool Keyworded(string key, YamlNode value) => key switch
    {
        _ when ContractGuard.ExampleData.Contains(key) => Data(value),
        Examples => value is YamlMappingNode named ? Any(named.Children.Values, Named) : Data(value),
        ServerVariables => false,
        _ when key.StartsWith(Extension, StringComparison.Ordinal) => false,
        _ => Walk(value, value is YamlMappingNode && ContractGuard.NamedMaps.Contains(key)),
    };

    /// <summary>A named example holds its data in its <c>value</c>.</summary>
    private static bool Named(YamlNode example) =>
        example is YamlMappingNode members && Any(members.Children, member => member.Key is YamlScalarNode { Value: ExampleValue } && Data(member.Value));

    private static bool Data(YamlNode node)
    {
        switch (node)
        {
            case YamlSequenceNode sequence:
                return Any(sequence.Children, Data);
            case YamlMappingNode mapping:
                return Any(mapping.Children.Values, Data);
            case YamlScalarNode { Value: "" } scalar when CoreSchemaScalar.TypeOf(scalar) == CoreSchemaType.Null:
                scalar.Value = "null";
                return true;
            default:
                return false;
        }
    }

    /// <summary>Whether one of them was written, each of them walked.</summary>
    private static bool Any<TNode>(IEnumerable<TNode> nodes, Func<TNode, bool> written) => nodes.Aggregate(false, (any, node) => written(node) | any);
}
