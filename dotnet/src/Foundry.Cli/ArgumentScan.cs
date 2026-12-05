using System.CommandLine;

namespace Foundry.Cli;

/// <summary>
/// What the raw tokens of a command line say, read as picocli (the Java command line) reads them, which System.CommandLine
/// does not: a value is the next token unless that is an option of the command or <c>--</c>, <c>--option=</c> is an empty
/// value, <c>--option:value</c> is no option, a flag or an option given twice is refused, and the reason of each refusal is
/// picocli's. System.CommandLine routes the command; this reads the options.
/// </summary>
internal sealed class ArgumentScan
{
    private readonly CommandModel model;
    private readonly string[] tokens;
    private readonly Dictionary<string, string> values = [];
    private readonly HashSet<string> flags = [];
    private readonly List<(int Index, string Token)> unmatched = [];
    private int auditIndex = int.MaxValue;
    private bool rootUsage;

    private ArgumentScan(CommandModel model, string[] tokens)
    {
        this.model = model;
        this.tokens = tokens;
    }

    /// <summary>The reason the tokens are refused while they are read (a missing, misplaced or repeated option); none otherwise.</summary>
    public string? Refusal { get; private set; }

    public bool Audit { get; private set; }

    /// <summary>Whether the usage that goes with the refusal is the audit command's: not when what nothing takes was written before the command.</summary>
    public bool AuditUsage => Audit && !rootUsage;

    public bool RootHelp => flags.Contains("root --help");

    public bool RootVersion => flags.Contains("root --version");

    public bool AuditHelp => flags.Contains("audit --help");

    public bool AuditVersion => flags.Contains("audit --version");

    public bool Asked => RootHelp || RootVersion || AuditHelp || AuditVersion;

    /// <summary>The value of this option as written, none when it is not.</summary>
    public string? Value(Option option) => values.GetValueOrDefault(option.Name);

    /// <summary>The refusals that come once every token is read, unless the help or the version is asked: the required option, then what nothing takes.</summary>
    public string? Incomplete()
    {
        if (Asked)
        {
            return null;
        }
        if (Audit && !values.ContainsKey(model.Contract.Name))
        {
            return "Missing required option: '--contract=<source>'";
        }
        if (unmatched.Count == 0)
        {
            return null;
        }
        rootUsage = unmatched[0].Index < auditIndex;
        return Unmatched();
    }

    public static ArgumentScan Of(CommandModel model, string[] tokens)
    {
        var scan = new ArgumentScan(model, tokens);
        scan.Read();
        return scan;
    }

    private void Read()
    {
        var separated = false;
        for (var index = 0; index < tokens.Length && Refusal is null; index++)
        {
            var token = tokens[index];
            if (separated)
            {
                unmatched.Add((index, token));
                continue;
            }
            if (token == "--")
            {
                separated = true;
                continue;
            }
            if (!Audit && token == "audit")
            {
                Audit = true;
                auditIndex = index;
                continue;
            }
            index = Audit ? AuditToken(index) : RootToken(index);
        }
    }

    private int RootToken(int index)
    {
        Refusal = IsFlagToken(tokens[index]) ? Flags("root", tokens[index]) : Unmatch(index);
        return index;
    }

    private static bool IsFlagName(string token) => token is "-h" or "--help" or "-V" or "--version";

    /// <summary>A flag, with or without a value (<c>--help=true</c>), or a cluster of short flags (<c>-hV</c>, <c>-hx</c>).</summary>
    private static bool IsFlagToken(string token)
    {
        var equals = token.IndexOf('=', StringComparison.Ordinal);
        var written = equals < 0 ? token : token[..equals];
        return IsFlagName(written) || (equals < 0 && written is ['-', 'h' or 'V', ..]);
    }

    /// <summary>
    /// The flags a token holds: each leading <c>h</c> or <c>V</c> of a short cluster (the rest is left unmatched, which a help
    /// or a version request ignores), or the flag with its boolean value.
    /// </summary>
    private string? Flags(string command, string token)
    {
        var equals = token.IndexOf('=', StringComparison.Ordinal);
        if (equals >= 0)
        {
            var name = token[..equals] is "-h" or "--help" ? "--help" : "--version";
            var value = token[(equals + 1)..];
            return value.Length > 0 && !value.Equals("true", StringComparison.OrdinalIgnoreCase) && !value.Equals("false", StringComparison.OrdinalIgnoreCase)
                ? "Invalid value for option '" + name + "': '" + value + "' is not a boolean"
                : Flag(command, name);
        }
        if (token.StartsWith("--", StringComparison.Ordinal))
        {
            return Flag(command, token);
        }
        foreach (var letter in token[1..].TakeWhile(letter => letter is 'h' or 'V'))
        {
            if (Flag(command, "-" + letter) is { } refusal)
            {
                return refusal;
            }
        }
        return null;
    }

    private string? Unmatch(int index)
    {
        unmatched.Add((index, tokens[index]));
        return null;
    }

    /// <summary>A flag the command knows is noted, or refused when it was already given.</summary>
    private string? Flag(string command, string token)
    {
        var name = token is "-h" or "--help" ? "--help" : "--version";
        return flags.Add(command + " " + name) ? null : "option '" + name + "' should be specified only once";
    }

    private int AuditToken(int index)
    {
        var token = tokens[index];
        if (IsFlagToken(token))
        {
            Refusal = Flags("audit", token);
            return index;
        }
        var equals = token.IndexOf('=', StringComparison.Ordinal);
        var written = equals < 0 ? token : token[..equals];
        var valued = model.Valued.FirstOrDefault(candidate => candidate.Option.Name == written || candidate.Option.Aliases.Contains(written));
        if (valued.Option is null)
        {
            Unmatch(index);
            return index;
        }
        var label = "'" + valued.Option.Name + "'";
        if (values.ContainsKey(valued.Option.Name))
        {
            Refusal = "option " + label + " (" + valued.Parameter + ") should be specified only once";
            return index;
        }
        if (equals >= 0)
        {
            var given = token[(equals + 1)..];
            if (given == "--" || IsAuditOption(given))
            {
                Refusal = "Expected parameter for option " + label + " but found '" + given + "'";
                return index;
            }
            values[valued.Option.Name] = given;
            return index;
        }
        if (index + 1 >= tokens.Length)
        {
            Refusal = "Missing required parameter for option " + label + " (" + valued.Parameter + ")";
            return index;
        }
        var next = tokens[index + 1];
        if (next == "--" || IsAuditOption(next))
        {
            Refusal = "Expected parameter for option " + label + " but found '" + next + "'";
            return index;
        }
        values[valued.Option.Name] = next;
        return index + 1;
    }

    private bool IsAuditOption(string token) =>
        (IsFlagToken(token) && !token.Contains('=', StringComparison.Ordinal))
        || model.Valued.Any(candidate => candidate.Option.Name == token || candidate.Option.Aliases.Contains(token));

    private string Unmatched()
    {
        var quoted = string.Join(", ", unmatched.Select(entry => "'" + entry.Token + "'"));
        if (unmatched[0].Token is ['-', _, ..])
        {
            return unmatched.Count == 1 ? "Unknown option: " + quoted : "Unknown options: " + quoted;
        }
        return unmatched.Count == 1
            ? "Unmatched argument at index " + unmatched[0].Index + ": " + quoted
            : "Unmatched arguments from index " + unmatched[0].Index + ": " + quoted;
    }
}
