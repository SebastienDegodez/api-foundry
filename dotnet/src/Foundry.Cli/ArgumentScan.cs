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

    private ArgumentScan(CommandModel model, string[] tokens)
    {
        this.model = model;
        this.tokens = tokens;
    }

    /// <summary>The reason the tokens are refused while they are read (a missing, misplaced or repeated option); none otherwise.</summary>
    public string? Refusal { get; private set; }

    public bool Audit { get; private set; }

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
        return unmatched.Count == 0 ? null : Unmatched();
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
                continue;
            }
            index = Audit ? AuditToken(index) : RootToken(index);
        }
    }

    private int RootToken(int index)
    {
        Refusal = IsFlag(tokens[index]) ? Flag("root", tokens[index]) : Unmatch(index);
        return index;
    }

    private static bool IsFlag(string token) => token is "-h" or "--help" or "-V" or "--version";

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
        if (IsFlag(token))
        {
            Refusal = Flag("audit", token);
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
            values[valued.Option.Name] = token[(equals + 1)..];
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
        IsFlag(token)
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
