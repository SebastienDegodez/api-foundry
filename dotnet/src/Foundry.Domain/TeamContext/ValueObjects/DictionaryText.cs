using Foundry.Domain.TeamSpace;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The text of a dictionary as a person edited it (E5.3). It holds no blank line: the first one is refused with
/// <see cref="DictionaryLineEmptyException"/>, naming its number from 1; the end of the last line is not a line. It is
/// written with the line endings of the file it revises, so that an edit changes only the lines the person changed.
/// </summary>
public sealed record DictionaryText(string Value)
{
    private const string WindowsEnding = "\r\n";
    private const string Ending = "\n";
    private const string Csv = ".csv";
    private const string Quote = "\"";

    /// <summary>
    /// This dictionary with the value added as its last line (E4.7): in a CSV, one line, between double quotes when it holds
    /// a comma or a double quote or begins or ends with a space (<c>""</c> for a double quote); in a YAML dictionary, one more
    /// list item written like its last one, as a promotion to the team memory writes it (<see cref="MemoryText"/>). Every
    /// other byte is kept: a CSV line ends as the last ended line of the file does.
    /// </summary>
    public DictionaryText Adding(DictionaryName name, MemoryValue added)
    {
        if (!name.Value.EndsWith(Csv, StringComparison.Ordinal))
        {
            return new DictionaryText(new MemoryText(Value).Adding(added).Value);
        }

        var ending = LastEnding();
        var body = Value.Length == 0 || Value.EndsWith(Ending, StringComparison.Ordinal) ? Value : Value + ending;
        return new DictionaryText(body + Cell(added.Text) + ending);
    }

    /// <summary>This text, refused at its first blank line.</summary>
    public DictionaryText CheckedFor(DictionaryName name)
    {
        var lines = Lines();
        var blank = Enumerable.Range(0, lines.Count).FirstOrDefault(index => string.IsNullOrWhiteSpace(lines[index]), -1);
        return blank < 0 ? this : throw new DictionaryLineEmptyException(name, blank + 1);
    }

    /// <summary>
    /// Its lines written as the current file writes its own: with <c>\r\n</c> when the current file has one, <c>\n</c>
    /// otherwise, and with a final line ending unless the current file ends without one.
    /// </summary>
    public DictionaryText WrittenLike(string current)
    {
        var ending = current.Contains(WindowsEnding, StringComparison.Ordinal) ? WindowsEnding : Ending;
        var last = current.Length == 0 || current.EndsWith(Ending, StringComparison.Ordinal) ? ending : "";
        var written = string.Concat(Lines().Select(line => line + ending));
        return new DictionaryText(written.EndsWith(ending, StringComparison.Ordinal) ? written[..^ending.Length] + last : written);
    }

    /// <summary>Its lines, cut at <c>\n</c>, <c>\r</c> or <c>\r\n</c>; the end of the last line is not a line.</summary>
    private List<string> Lines()
    {
        using StringReader reader = new(Value);
        List<string> lines = [];
        while (reader.ReadLine() is { } line)
        {
            lines.Add(line);
        }

        return lines;
    }

    /// <summary>The ending of its last ended line: <c>\r\n</c> or <c>\n</c>.</summary>
    private string LastEnding()
    {
        var last = Value.LastIndexOf(Ending, StringComparison.Ordinal);
        return last > 0 && string.CompareOrdinal(Value, last - 1, WindowsEnding, 0, WindowsEnding.Length) == 0 ? WindowsEnding : Ending;
    }

    private static string Cell(string text)
    {
        var quoted = text.Contains(',', StringComparison.Ordinal) || text.Contains(Quote, StringComparison.Ordinal) || text != text.Trim();
        return quoted ? Quote + text.Replace(Quote, Quote + Quote, StringComparison.Ordinal) + Quote : text;
    }
}
