using System.Text.RegularExpressions;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// A Markdown read as CommonMark reads its fenced code blocks: a line of three backticks or more, its info string free of
/// backticks, opens one; only a line of at least as many backticks, and nothing else, closes it; a block left open runs to
/// the end of the document, and fails here. The lines of each block, and outside them the non-blank lines.
/// </summary>
internal static partial class MarkdownBlocks
{
    public static (List<IReadOnlyList<string>> Blocks, List<string> Outside) Of(string markdown)
    {
        var blocks = new List<IReadOnlyList<string>>();
        var outside = new List<string>();
        List<string>? open = null;
        var fence = 0;
        foreach (var line in markdown.Split('\n'))
        {
            if (open is null && Opening().Match(line) is { Success: true } opening)
            {
                (open, fence) = ([], opening.Groups[1].Length);
                blocks.Add(open);
                continue;
            }

            if (open is not null && Closing().Match(line) is { Success: true } closing && closing.Groups[1].Length >= fence)
            {
                open = null;
                continue;
            }

            if (open is not null)
            {
                open.Add(line);
            }
            else if (line.Trim().Length > 0)
            {
                outside.Add(line);
            }
        }

        Assert.Null(open);
        return (blocks, outside);
    }

    [GeneratedRegex("^ {0,3}(`{3,})[^`]*$")]
    private static partial Regex Opening();

    [GeneratedRegex("^ {0,3}(`{3,}) *$")]
    private static partial Regex Closing();
}
