using System.Text;

namespace Foundry.Cli;

/// <summary>An option as the usage help shows it: its names (short first, then by length), its parameter label and its words.</summary>
internal sealed record OptionHelp(string[] Names, string? Parameter, string Description, bool Required = false)
{
    public string? Short => Names.FirstOrDefault(name => !name.StartsWith("--", StringComparison.Ordinal));

    public IEnumerable<string> Longs => Names.Where(name => name.StartsWith("--", StringComparison.Ordinal));

    /// <summary>The long names, the parameter written after the last one: <c>--lang, --language=fr|en</c>.</summary>
    public string LongText => string.Join(", ", Longs) + (Parameter is null ? string.Empty : "=" + Parameter);

    /// <summary>The option as the synopsis writes it, by its shortest long name.</summary>
    public string Synopsis => Longs.OrderBy(name => name.Length).First() + (Parameter is null ? string.Empty : "=" + Parameter);
}

/// <summary>A command as the usage help shows it: its path, its words, its options and its subcommands.</summary>
internal sealed record CommandHelp(string Path, string Description, IReadOnlyList<OptionHelp> Options, IReadOnlyList<(string Name, string Description)> Commands)
{
    /// <summary>The parameters the command takes after its options (<c>&lt;api&gt;</c>), each with its words; none for most commands.</summary>
    public IReadOnlyList<(string Label, string Description)> Parameters { get; init; } = [];
}

/// <summary>
/// The usage help of a command, laid out as picocli lays it out: an 80 column synopsis, the description, the options
/// sorted by name with their words wrapped under a column, then the commands.
/// </summary>
internal static class UsageHelp
{
    private const int Width = 80;
    private const int OptionIndent = 6;
    private const int LongColumn = 20;
    private const int Gap = 3;

    public static string Of(CommandHelp command)
    {
        var text = new StringBuilder();
        Synopsis(command).ToList().ForEach(line => text.Append(line).Append('\n'));
        Wrapped(command.Description, Width, string.Empty, string.Empty).ToList().ForEach(line => text.Append(line).Append('\n'));
        Parameters(command).ToList().ForEach(line => text.Append(line).Append('\n'));
        Options(command).ToList().ForEach(line => text.Append(line).Append('\n'));
        Commands(command).ToList().ForEach(line => text.Append(line).Append('\n'));
        return text.ToString();
    }

    private static List<string> Synopsis(CommandHelp command)
    {
        // picocli's order: the short flags clustered, then the options by arity (flags first), then by name; a required one has no brackets.
        var clustered = command.Options.Where(option => option.Short is not null && option.Parameter is null && !option.Required).OrderBy(Key, Comparer).ToList();
        var rest = command.Options.Except(clustered).OrderBy(option => option.Parameter is null ? 0 : 1).ThenBy(Key, Comparer).ToList();
        var elements = new List<string>();
        if (clustered.Count > 0)
        {
            elements.Add("[-" + string.Concat(clustered.Select(option => option.Short![1..])) + "]");
        }
        elements.AddRange(rest.Select(option => option.Required ? option.Synopsis : "[" + option.Synopsis + "]"));
        elements.AddRange(command.Parameters.Select(parameter => parameter.Label));
        if (command.Commands.Count > 0)
        {
            elements.Add("[COMMAND]");
        }
        var prefix = "Usage: " + command.Path + " ";
        return Wrapped(string.Join(' ', elements), Width, prefix, new string(' ', prefix.Length));
    }

    /// <summary>The parameters, as picocli lists positional parameters: before the options, at their indent and column.</summary>
    private static IEnumerable<string> Parameters(CommandHelp command) => command.Parameters.SelectMany(parameter => Parameter(parameter.Label, parameter.Description));

    private static IEnumerable<string> Parameter(string label, string description)
    {
        var column = OptionIndent + LongColumn + Gap;
        var head = new string(' ', OptionIndent) + label;
        var lines = Wrapped(description, Width - column, string.Empty, "  ");
        return label.Length > LongColumn + Gap - 1
            ? [head, .. lines.Select(line => new string(' ', column) + line)]
            : lines.Select((line, index) => (index == 0 ? head : string.Empty).PadRight(column) + line);
    }

    private static IEnumerable<string> Options(CommandHelp command)
    {
        var options = Sorted(command.Options);
        var longColumn = Math.Min(LongColumn, options.Max(option => option.LongText.Length));
        var descriptionColumn = OptionIndent + longColumn + Gap;
        return options.SelectMany(option => Row(option, descriptionColumn, longColumn));
    }

    private static IEnumerable<string> Row(OptionHelp option, int descriptionColumn, int longColumn)
    {
        var head = (option.Short is { } shortName ? "  " + shortName + ", " : new string(' ', OptionIndent)) + option.LongText;
        var lines = Wrapped(option.Description, Width - descriptionColumn, string.Empty, "  ");
        var indent = new string(' ', descriptionColumn);
        if (option.LongText.Length > longColumn + Gap - 1)
        {
            return [head, .. lines.Select(line => indent + line)];
        }
        return lines.Select((line, index) => index == 0 ? head.PadRight(descriptionColumn) + line : indent + line);
    }

    private static IEnumerable<string> Commands(CommandHelp command)
    {
        if (command.Commands.Count == 0)
        {
            return [];
        }
        var column = 2 + command.Commands.Max(entry => entry.Name.Length) + 2;
        return ["Commands:", .. command.Commands.SelectMany(entry =>
            Wrapped(entry.Description, Width - column, string.Empty, "  ")
                .Select((line, index) => index == 0 ? ("  " + entry.Name).PadRight(column) + line : new string(' ', column) + line))];
    }

    private static List<OptionHelp> Sorted(IReadOnlyList<OptionHelp> options) => [.. options.OrderBy(Key, Comparer)];

    private static readonly StringComparer Comparer = StringComparer.Ordinal;

    /// <summary>What picocli sorts an option by: its shortest name without the dashes, in lower case (<c>-V</c> sorts as <c>v</c>).</summary>
    private static string Key(OptionHelp option) => option.Names.OrderBy(name => name.Length).First().TrimStart('-').ToLowerInvariant();

    /// <summary>
    /// The text filled greedily into lines of at most <paramref name="width"/> characters, the first after <paramref name="first"/>,
    /// the next after <paramref name="next"/> (both count in the width), as picocli fills a column: segment by segment, a segment
    /// being what a line break iterator cuts (a word with the spaces after it, or a word cut after a stop, a comma or a closing
    /// bracket), its trailing spaces counting; a hyphen never breaks a line.
    /// </summary>
    private static List<string> Wrapped(string text, int width, string first, string next)
    {
        var lines = new List<string>();
        var line = new StringBuilder(first);
        var placed = false;
        foreach (var segment in Segments(text))
        {
            if (placed && line.Length + segment.Length > width)
            {
                lines.Add(line.ToString().TrimEnd());
                line = new StringBuilder(next);
            }
            line.Append(segment);
            placed = true;
        }
        lines.Add(line.ToString().TrimEnd());
        return lines;
    }

    private const string AfterWord = "!%),.:;?]}\u2019\u2014";

    /// <summary>
    /// Where a line break iterator allows a break, for the characters the help texts use: after a run of spaces, after a
    /// punctuation that closes a word (<c>. , : ; ! ? % ) ] }</c>) when a word follows at once, except between the digits of a
    /// number, and before an opening bracket that follows a word.
    /// </summary>
    private static List<string> Segments(string text)
    {
        var segments = new List<string>();
        var start = 0;
        for (var index = 0; index < text.Length - 1; index++)
        {
            if (BreaksAfter(text, index))
            {
                segments.Add(text[start..(index + 1)]);
                start = index + 1;
            }
        }
        segments.Add(text[start..]);
        return segments;
    }

    private static bool BreaksAfter(string text, int index)
    {
        var current = text[index];
        var following = text[index + 1];
        if (current == ' ')
        {
            return following != ' ';
        }
        if (AfterWord.Contains(current, StringComparison.Ordinal))
        {
            return following != ' ' && !AfterWord.Contains(following, StringComparison.Ordinal) && !InNumber(text, index);
        }
        return following is '(' or '[' && current is not ('(' or '[');
    }

    /// <summary>Whether this stop or comma sits between the digits of a number (<c>0.9</c>, <c>2.1.0</c>) that is not the tail of a word (<c>API-1.3</c>).</summary>
    private static bool InNumber(string text, int index)
    {
        if (text[index] is not ('.' or ',') || index == 0 || !char.IsAsciiDigit(text[index - 1]) || !char.IsAsciiDigit(text[index + 1]))
        {
            return false;
        }
        var before = index - 1;
        while (before >= 0 && (char.IsAsciiDigit(text[before]) || text[before] is '.' or ','))
        {
            before--;
        }
        return before < 0 || !(char.IsLetter(text[before]) || text[before] == '-');
    }
}
