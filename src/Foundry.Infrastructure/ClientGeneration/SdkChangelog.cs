namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The changelog of an SDK repository (EP-007), the team's own file, in which a regeneration writes one entry: under a heading of
/// the second level, before the first one of the file, one of the changes not released yet (« ## [Unreleased] ») left above it, or
/// at its end when it has none. Everything else stays character for
/// character, and the entry ends its lines as the file does. A heading in a code block or in a comment is no heading.
/// </summary>
internal sealed class SdkChangelog
{
    private readonly IReadOnlyList<string> lines;
    private readonly string newline;

    /// <summary>The changelog of this text; that of a repository without one starts with its title.</summary>
    public SdkChangelog(string? text)
    {
        var written = text ?? "# Changelog\n";
        newline = written.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        lines = [.. LinesOf(written)];
    }

    /// <summary>The text once this entry is its first.</summary>
    public string Headed(string heading, IReadOnlyList<string> entry)
    {
        var place = Headings().Where(heading => !IsUnreleased(lines[heading])).Append(lines.Count).First();
        return Text(lines.Take(place), Written([heading, string.Empty, .. entry]), lines.Skip(place));
    }

    /// <summary>
    /// The text once this entry replaces the one a regeneration wrote on the same pull request: the lines the team added to it, or
    /// changed, stay where they are (<see cref="SdkTeamNotes"/>). An entry the team removed is written again, at the head.
    /// </summary>
    public string Replaced(IReadOnlyList<string> held, SdkChangelog main, string heading, IReadOnlyList<string> entry) => SectionOf(held, main) is var (from, to)
        ? Text(lines.Take(from), Written(TheTeams(held, from, to).In([heading, string.Empty, .. entry])), lines.Skip(to))
        : Headed(heading, entry);

    /// <summary>The text without the entry a regeneration wrote on the pull request; what the team wrote in it stays under its heading.</summary>
    public string Withdrawn(IReadOnlyList<string> held, SdkChangelog main)
    {
        if (SectionOf(held, main) is not var (from, to))
        {
            return string.Concat(lines);
        }

        var kept = TheTeams(held, from, to);
        return Text(lines.Take(from), kept.Any ? Written(kept.In([lines[from].TrimEnd()])) : [], lines.Skip(to));
    }

    /// <summary>
    /// The lines of the section of this entry, found by its first line, which names the contract; none when the team removed it: an
    /// entry the main branch already tells is never the one of the pull request.
    /// </summary>
    private (int From, int To)? SectionOf(IReadOnlyList<string> held, SdkChangelog main)
    {
        var named = NamedBy(held);
        int[] headings = [.. Headings()];
        if (named.Length <= main.NamedBy(held).Length || !headings.Any(heading => heading < named[0]))
        {
            return null;
        }

        return (headings.Last(heading => heading < named[0]), headings.Append(lines.Count).First(heading => heading > named[0]));
    }

    private int[] NamedBy(IReadOnlyList<string> held) => [.. Enumerable.Range(0, lines.Count).Where(at => lines[at].Trim() == held[0])];

    /// <summary>What the team wrote in this section.</summary>
    private SdkTeamNotes TheTeams(IReadOnlyList<string> held, int from, int to) => new(held, lines.Take(to).Skip(from + 1).Select(line => line.TrimEnd('\r', '\n')));

    /// <summary>The lines of the headings of the second level.</summary>
    private IEnumerable<int> Headings()
    {
        string? until = null;
        for (var at = 0; at < lines.Count; at++)
        {
            var line = lines[at].Trim();
            if (until is not null)
            {
                until = line.Contains(until, StringComparison.Ordinal) ? null : until;
                continue;
            }

            until = OpenedBy(line.TrimStart(' ', '-', '*', '+'));
            if (lines[at].StartsWith("## ", StringComparison.Ordinal))
            {
                yield return at;
            }
        }
    }

    private static bool IsUnreleased(string heading) => heading.TrimStart('#', ' ', '[').StartsWith("Unreleased", StringComparison.OrdinalIgnoreCase);

    /// <summary>What closes the code block or the comment this line opens, its mark of a list left out; none when it opens none, as a code span of three backticks.</summary>
    private static string? OpenedBy(string line) => line switch
    {
        _ when line.StartsWith("```", StringComparison.Ordinal) && !line.TrimStart('`').Contains('`') => "```",
        _ when line.StartsWith("~~~", StringComparison.Ordinal) => "~~~",
        _ when line.StartsWith("<!--", StringComparison.Ordinal) && !line.Contains("-->", StringComparison.Ordinal) => "-->",
        _ => null,
    };

    /// <summary>These lines, ended as the file ends its own, and a blank one after them.</summary>
    private IEnumerable<string> Written(IEnumerable<string> written) => written.Append(string.Empty).Select(line => line + newline);

    /// <summary>The whole text: a blank line before what is written, none after it at the end of the file.</summary>
    private string Text(IEnumerable<string> before, IEnumerable<string> written, IEnumerable<string> after)
    {
        var (head, tail) = (string.Concat(before), string.Concat(after));
        var entry = string.Concat(written);
        if (entry.Length == 0)
        {
            return head + tail;
        }

        var ended = head.Length == 0 || head.EndsWith('\n') ? head : head + newline;
        var separated = ended.Length == 0 || ended.EndsWith(newline + newline, StringComparison.Ordinal) ? ended : ended + newline;
        return separated + (tail.Length == 0 ? entry[..^newline.Length] : entry) + tail;
    }

    /// <summary>The lines of a text, each with what ends it.</summary>
    private static IEnumerable<string> LinesOf(string text)
    {
        var start = 0;
        while (start < text.Length)
        {
            var end = text.IndexOf('\n', start) is var found and >= 0 ? found + 1 : text.Length;
            yield return text[start..end];
            start = end;
        }
    }
}
