using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The headings of a Markdown text (CommonMark), those of a block of code left out: marked by <c>#</c>, or underlined.</summary>
internal static class MarkdownHeadings
{
    private const int DeepestLevel = 6;
    private const int ShortestFence = 3;

    private static readonly char[] Emphasis = ['*', '`'];

    /// <summary>The words of the first heading that has some; none without one.</summary>
    internal static string? FirstOf(string text)
    {
        var lines = OutsideCode(PlainText.Lines(text)).ToList();
        return lines.Select((line, index) => HeadingAt(line, lines.ElementAtOrDefault(index + 1) ?? string.Empty)).FirstOrDefault(heading => heading.Length > 0);
    }

    private static string HeadingAt(string line, string next) => IsUnderline(next) && MarksOf(line) == 0 ? Words(line) : Marked(line);

    /// <summary>The words of a line marked by one to six <c>#</c> and a blank; empty for any other line.</summary>
    private static string Marked(string line)
    {
        var level = MarksOf(line);
        return level is > 0 and <= DeepestLevel && char.IsWhiteSpace(line.Trim().ElementAtOrDefault(level)) ? Words(line.Trim()[level..].TrimEnd().TrimEnd('#')) : string.Empty;
    }

    private static int MarksOf(string line) => line.Trim().TakeWhile(character => character == '#').Count();

    private static string Words(string written) => string.Concat(written.Split(Emphasis)).Trim();

    private static bool IsUnderline(string line) => line.Trim() is { Length: > 0 } marks && (marks.All(mark => mark == '=') || marks.All(mark => mark == '-'));

    /// <summary>The lines outside the blocks of code, each block replaced by an empty line.</summary>
    private static IEnumerable<string> OutsideCode(IEnumerable<string> lines)
    {
        var opened = string.Empty;
        foreach (var line in lines)
        {
            var inside = opened.Length > 0;
            opened = NextFence(opened, FenceOf(line), line);
            yield return inside || opened.Length > 0 ? string.Empty : line;
        }
    }

    /// <summary>The fence open after this line: a block is closed by a fence of the same mark, at least as long and alone on its line.</summary>
    private static string NextFence(string opened, string fence, string line)
    {
        if (opened.Length == 0)
        {
            return fence;
        }

        return fence.StartsWith(opened, StringComparison.Ordinal) && line.Trim() == fence ? string.Empty : opened;
    }

    /// <summary>The fence this line begins with, at least three <c>`</c> or <c>~</c>; empty without one.</summary>
    private static string FenceOf(string line)
    {
        var start = line.TrimStart();
        var fence = string.Concat(start.TakeWhile(character => character is '`' or '~' && character == start[0]));
        return fence.Length >= ShortestFence ? fence : string.Empty;
    }
}
