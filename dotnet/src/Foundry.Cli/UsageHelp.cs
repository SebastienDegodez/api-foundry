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
    public string Synopsis => Longs.First() + (Parameter is null ? string.Empty : "=" + Parameter);
}

/// <summary>A command as the usage help shows it: its path, its words, its options and its subcommands.</summary>
internal sealed record CommandHelp(string Path, string Description, IReadOnlyList<OptionHelp> Options, IReadOnlyList<(string Name, string Description)> Commands);

/// <summary>
/// The usage help of a command, laid out as the Java command line (picocli) lays it out, so that the help of both is the
/// same text: an 80 column synopsis, the description, the options sorted by name with their words wrapped under a column,
/// then the commands.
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
        Options(command).ToList().ForEach(line => text.Append(line).Append('\n'));
        Commands(command).ToList().ForEach(line => text.Append(line).Append('\n'));
        return text.ToString();
    }

    private static List<string> Synopsis(CommandHelp command)
    {
        var options = Sorted(command.Options);
        var shorts = options.Where(option => option.Short is not null && option.Parameter is null && !option.Required).Select(option => option.Short![1..]);
        var elements = new List<string>();
        if (shorts.Any())
        {
            elements.Add("[-" + string.Concat(shorts) + "]");
        }
        elements.AddRange(options.Where(option => option.Required).Select(option => option.Synopsis));
        elements.AddRange(options.Where(option => !option.Required && (option.Short is null || option.Parameter is not null)).Select(option => "[" + option.Synopsis + "]"));
        if (command.Commands.Count > 0)
        {
            elements.Add("[COMMAND]");
        }
        var prefix = "Usage: " + command.Path + " ";
        return Wrapped(string.Join(' ', elements), Width, prefix, new string(' ', prefix.Length));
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
        if (option.LongText.Length > longColumn)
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

    private static List<OptionHelp> Sorted(IReadOnlyList<OptionHelp> options) =>
        [.. options.OrderBy(option => option.Longs.First().TrimStart('-').ToLowerInvariant(), StringComparer.Ordinal)];

    /// <summary>The words filled greedily into lines of at most <paramref name="width"/> characters, the first after <paramref name="first"/>, the next after <paramref name="next"/> (both count in the width).</summary>
    private static List<string> Wrapped(string text, int width, string first, string next)
    {
        var lines = new List<string>();
        var line = new StringBuilder(first);
        var empty = true;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var lead = empty ? 0 : 1;
            if (!empty && line.Length + lead + word.Length > width)
            {
                lines.Add(line.ToString());
                line = new StringBuilder(next);
                lead = 0;
            }
            line.Append(lead == 1 ? " " : string.Empty).Append(word);
            empty = false;
        }
        lines.Add(line.ToString());
        return lines;
    }
}
