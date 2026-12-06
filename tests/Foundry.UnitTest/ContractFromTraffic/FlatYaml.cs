using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.ContractFromTraffic;

/// <summary>
/// Reads a YAML document back with YamlDotNet and lays it out one line per scalar, its keys joined by <c>' > '</c> and
/// the index of a sequence element in brackets: <c>paths > /orders > post > requestBody > required: true</c>. What the
/// scenarios read the written document's structure from.
/// </summary>
internal static class FlatYaml
{
    public const string Separator = " > ";

    public static IReadOnlyList<string> Lines(string yaml)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(yaml));
        var lines = new List<string>();
        Flatten(string.Empty, stream.Documents[0].RootNode, lines);
        return lines;
    }

    /// <summary>The distinct paths of an OpenAPI document, in their order.</summary>
    public static IReadOnlyList<string> Paths(string yaml) =>
        [.. Lines(yaml).Where(line => line.StartsWith("paths" + Separator, StringComparison.Ordinal))
            .Select(line => line.Split(Separator, 3)[1])
            .Distinct()];

    private static void Flatten(string at, YamlNode node, List<string> lines)
    {
        switch (node)
        {
            case YamlMappingNode mapping:
                foreach (var (key, value) in mapping.Children)
                {
                    var name = ((YamlScalarNode)key).Value!;
                    Flatten(at.Length == 0 ? name : at + Separator + name, value, lines);
                }
                break;
            case YamlSequenceNode sequence:
                for (int index = 0; index < sequence.Children.Count; index++)
                {
                    Flatten(at + "[" + index + "]", sequence.Children[index], lines);
                }
                break;
            case YamlScalarNode scalar:
                lines.Add(at + ": " + scalar.Value);
                break;
        }
    }
}
