using System.Globalization;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// A generated document as one line per scalar, its keys joined by <c>' &gt; '</c>, the index of a sequence element in
/// brackets. Port of FlatDocument.java (test helper).
/// </summary>
internal static class FlatDocument
{
    internal static IReadOnlyList<string> Lines(IDocumentNode document)
    {
        var lines = new List<string>();
        Flatten("", document, lines);
        return lines;
    }

    /// <summary>The lines under that prefix, the prefix taken off.</summary>
    internal static IReadOnlyList<string> Under(IDocumentNode document, string prefix) =>
        [.. Lines(document).Where(line => line.StartsWith(prefix, StringComparison.Ordinal)).Select(line => line[prefix.Length..])];

    private static void Flatten(string at, IDocumentNode node, List<string> lines)
    {
        switch (node)
        {
            case DocumentMapping mapping:
                if (mapping.Entries.Count == 0)
                {
                    lines.Add(at + ": {}");
                }

                foreach (var (key, value) in mapping.Entries)
                {
                    Flatten(at.Length == 0 ? key : at + " > " + key, value, lines);
                }

                break;
            case DocumentSequence sequence:
                for (int index = 0; index < sequence.Elements.Count; index++)
                {
                    Flatten(at + "[" + index.ToString(CultureInfo.InvariantCulture) + "]", sequence.Elements[index], lines);
                }

                break;
            case DocumentText text:
                lines.Add(at + ": " + text.Value);
                break;
            case DocumentNumber number:
                lines.Add(at + ": " + number.Value.ToString(CultureInfo.InvariantCulture));
                break;
            case DocumentFlag flag:
                lines.Add(at + ": " + (flag.Value ? "true" : "false"));
                break;
        }
    }
}
