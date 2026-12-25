namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// What the team wrote in the entry of a pull request still open (EP-007): the lines a regeneration did not write, blank lines
/// included, each run of them told by the line of Foundry it follows and by the section it is in (« ### Cassant »), so that they
/// are put back at the same place of the next entry.
/// </summary>
internal sealed class SdkTeamNotes
{
    /// <summary>Stands for the heading of the entry, whose text may change: what comes first.</summary>
    private const string Top = "";

    private readonly List<(string After, string Section, string[] Lines)> notes = [];

    /// <summary>The notes among these lines, those under the heading of an entry in which Foundry wrote <paramref name="held"/>.</summary>
    public SdkTeamNotes(IReadOnlyList<string> held, IEnumerable<string> lines)
    {
        var foundry = held.Where(line => line.Length > 0).ToHashSet(StringComparer.Ordinal);
        var (after, section) = (Top, Top);
        var run = new List<string>();
        foreach (var line in lines)
        {
            if (!foundry.Contains(line.TrimEnd()))
            {
                run.Add(line);
                continue;
            }

            Note(after, section, run);
            run = [];
            after = line.TrimEnd();
            section = IsSection(after) ? after : section;
        }

        Note(after, section, run);
    }

    public bool Any => notes.Count > 0;

    /// <summary>These lines, an entry from its heading, with the notes: after the same line of Foundry, else at the end of the same section, which is written again when it is gone.</summary>
    public IReadOnlyList<string> In(IEnumerable<string> entry)
    {
        var written = entry.ToList();
        foreach (var (after, section, lines) in notes)
        {
            if (PlaceOf(after, written) is >= 0 and var same)
            {
                written.InsertRange(same + 1, lines);
                continue;
            }

            if (PlaceOf(section, written) < 0)
            {
                written.AddRange([string.Empty, section]);
            }

            var next = written.FindIndex(PlaceOf(section, written) + 1, IsSection);
            var last = written.FindLastIndex((next < 0 ? written.Count : next) - 1, line => !string.IsNullOrWhiteSpace(line));
            written.InsertRange(last + 1, lines.SkipWhile(string.IsNullOrWhiteSpace).Prepend(string.Empty));
        }

        return written;
    }

    private static int PlaceOf(string line, List<string> written) => line == Top ? 0 : written.IndexOf(line);

    private static bool IsSection(string line) => line.StartsWith("### ", StringComparison.Ordinal);

    private void Note(string after, string section, List<string> run)
    {
        var last = run.FindLastIndex(line => !string.IsNullOrWhiteSpace(line));
        if (last >= 0)
        {
            notes.Add((after, section, [.. run.Take(last + 1)]));
        }
    }
}
