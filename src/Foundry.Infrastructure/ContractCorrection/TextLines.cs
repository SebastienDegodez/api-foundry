using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractCorrection;

/// <summary>The text of one line from one column to another, replaced.</summary>
internal sealed record Replacement(int Line, int Start, int End, string Text);

/// <summary>
/// A change of whole lines, applied from the last line up: lines inserted after a line, or a line removed; at the same
/// line, an insertion before a removal.
/// </summary>
internal interface ILineChange
{
    int Line { get; }

    int Order { get; }

    /// <summary>How deep the change is nested: the indentation of its first line.</summary>
    int Depth { get; }

    void ApplyTo(TextLines text);
}

/// <summary>Lines inserted after a line.</summary>
internal sealed record Insertion(int After, IReadOnlyList<string> Lines) : ILineChange
{
    public int Line => After;

    public int Order => 1;

    public int Depth => Lines[0].Length - TextLines.StripLeading(Lines[0]).Length;

    public void ApplyTo(TextLines text) => text.Insert(this);
}

/// <summary>A line removed, with its line ending.</summary>
internal sealed record Removal(int Line) : ILineChange
{
    public int Order => 0;

    public int Depth => 0;

    public void ApplyTo(TextLines text) => text.Remove(Line);
}

/// <summary>
/// A text as its lines and the line ending of each, so that it is joined again byte for byte; the last line has no
/// ending when the text has no final one. Lines are cut at every YAML line break (also at U+0085, U+2028 and U+2029).
/// </summary>
internal sealed class TextLines
{
    private readonly List<string> lines;
    private readonly List<string> endings;

    private TextLines(List<string> lines, List<string> endings)
    {
        this.lines = lines;
        this.endings = endings;
    }

    public static TextLines Of(string content)
    {
        var lines = new List<string>();
        var endings = new List<string>();
        var from = 0;
        while (from < content.Length)
        {
            var end = from;
            while (end < content.Length && !IsLineEnd(content[end]))
            {
                end++;
            }
            var ending = Ending(content, end);
            lines.Add(content[from..end]);
            endings.Add(ending);
            from = end + ending.Length;
        }
        return new TextLines(lines, endings);
    }

    /// <summary>
    /// The span of a one-line value, where the target is replaced, quotes kept; none when the marks fall outside the
    /// text.
    /// </summary>
    public Replacement? Replacement(Place start, Place end, string target, string corrected)
    {
        if (!Holds(start.Line) || end.Column > lines[start.Line].Length || start.Column > end.Column)
        {
            return null;
        }
        var written = lines[start.Line][start.Column..end.Column];
        return written.Contains(target, StringComparison.Ordinal)
            ? new Replacement(start.Line, start.Column, end.Column, written.Replace(target, corrected, StringComparison.Ordinal))
            : null;
    }

    /// <summary>Whether the text has that line.</summary>
    public bool Holds(int line) => line >= 0 && line < lines.Count;

    /// <summary>Whether an alias <c>*name</c> follows that key on its line.</summary>
    public bool AliasAfter(Place key)
    {
        if (!Holds(key.Line) || key.Column > lines[key.Line].Length)
        {
            return false;
        }
        var rest = StripLeading(lines[key.Line][key.Column..]);
        return rest.StartsWith(':') && StripLeading(rest[1..]).StartsWith('*');
    }

    public void Replace(Replacement replacement)
    {
        var line = lines[replacement.Line];
        lines[replacement.Line] = line[..replacement.Start] + replacement.Text + line[replacement.End..];
    }

    /// <summary>The line at that index, none outside the text.</summary>
    public string? Line(int index) => Holds(index) ? lines[index] : null;

    public void Remove(int line)
    {
        lines.RemoveAt(line);
        endings.RemoveAt(line);
    }

    public void Insert(Insertion insertion)
    {
        var after = insertion.After;
        var last = endings[after];
        var ending = last.Length > 0 ? last : FirstEnding();
        endings[after] = ending;
        lines.InsertRange(after + 1, insertion.Lines);
        var added = insertion.Lines.Select(_ => ending).ToList();
        added[^1] = last;
        endings.InsertRange(after + 1, added);
    }

    public string Joined() => string.Concat(lines.Zip(endings, (line, ending) => line + ending));

    /// <summary>The text without its leading white space.</summary>
    public static string StripLeading(string text)
    {
        var start = 0;
        while (start < text.Length && IsSpace(text[start]))
        {
            start++;
        }
        return text[start..];
    }

    /// <summary>The text without its trailing white space.</summary>
    public static string StripTrailing(string text)
    {
        var end = text.Length;
        while (end > 0 && IsSpace(text[end - 1]))
        {
            end--;
        }
        return text[..end];
    }

    private static bool IsSpace(char character) => string.IsNullOrWhiteSpace(character.ToString());

    private string FirstEnding() => endings.FirstOrDefault(text => text.Length > 0) ?? "\n";

    private static bool IsLineEnd(char character) => character is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029';

    private static string Ending(string content, int at)
    {
        if (at == content.Length)
        {
            return string.Empty;
        }
        return content[at] == '\r' && at + 1 < content.Length && content[at + 1] == '\n' ? "\r\n" : content[at].ToString();
    }
}
