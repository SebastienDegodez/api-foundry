using Foundry.Infrastructure.OpenApi;
using YamlDotNet.Core;
using YamlDotNet.Core.Tokens;

namespace Foundry.Infrastructure.Yaml;

/// <summary>
/// The comments of a contract written in YAML or in JSON, which is YAML too: its scanner tells them from the texts that only look like one, a
/// <c>#</c> in quotes or in a block.
/// </summary>
internal static class YamlComments
{
    /// <summary>A mark of byte order that starts a file is none of its text: the scanner takes it for a word.</summary>
    internal const char ByteOrder = '\uFEFF';

    /// <summary>Where each comment stands, in order; none at all when the text is beyond the reading limits or is not YAML.</summary>
    internal static IReadOnlyList<(int Start, int End)>? In(string content)
    {
        var text = content.TrimStart(ByteOrder);
        try
        {
            return ContractGuard.IsWithinLimits(text) ? Scanned(text, content.Length - text.Length) : null;
        }
        catch (Exception unreadable) when (unreadable is InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    private static List<(int Start, int End)> Scanned(string text, int before)
    {
        var comments = new List<(int, int)>();
        var scanner = new Scanner(new StringReader(text), skipComments: false);
        while (scanner.MoveNext())
        {
            if (scanner.Current is Comment comment)
            {
                comments.Add((before + (int)comment.Start.Index, before + (int)comment.End.Index));
            }
        }

        return comments;
    }
}
