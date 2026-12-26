using System.Globalization;

namespace Foundry.Cli;

/// <summary>
/// What the raw tokens of a command line say, read by the picocli rules the golden outputs pin, which System.CommandLine
/// does not follow: a value is the next token unless that is an option of the command or <c>--</c>, <c>--option=</c> is an
/// empty value, <c>--option:value</c> is no option, a flag or an option given twice is refused, a number is read as
/// <see cref="ParseInt"/> reads it, and the reason of each refusal is picocli's. System.CommandLine routes the command;
/// this reads the options, command by command: a command's options are those written after its name and before its
/// subcommand's.
/// </summary>
internal sealed class ArgumentScan
{
    private readonly string[] tokens;
    private readonly List<Level> levels;
    private Level current;

    /// <summary>Whether <c>--</c> was read: every token after it is what nothing takes.</summary>
    private bool separated;

    private ArgumentScan(CommandModel model, string[] tokens)
    {
        this.tokens = tokens;
        current = new Level(model.Root, -1);
        levels = [current];
        Refusing = model.Root;
    }

    /// <summary>The reason the tokens are refused while they are read (a missing, misplaced, repeated or ill-typed option); none otherwise.</summary>
    public string? Refusal { get; private set; }

    /// <summary>The command the tokens name: the deepest one reached.</summary>
    public CommandNode Command => levels[^1].Node;

    /// <summary>The command whose usage goes with a refusal: the one that refuses, the root when what nothing takes was written before a command.</summary>
    public CommandNode Refusing { get; private set; }

    /// <summary>The commands the tokens name, the root first.</summary>
    public IEnumerable<CommandNode> Path => levels.Select(level => level.Node);

    /// <summary>
    /// What was asked of the command line besides running a command, as picocli answers it: the first command, from the root,
    /// whose help was asked (its usage), else whose version was asked (its version); none when neither was.
    /// </summary>
    public (CommandNode Node, bool Help)? Request =>
        levels.Select(level => level.Flags.ContainsKey(level.Node.Help) ? (level.Node, true) : level.Flags.ContainsKey(level.Node.Version) ? (level.Node, false) : ((CommandNode, bool)?)null)
            .FirstOrDefault(request => request is not null);

    public bool Asked => Request is not null;

    /// <summary>The parameter written after the deepest command (<c>&lt;api&gt;</c>), none when it is not.</summary>
    public string? Argument => levels[^1].Arguments.FirstOrDefault();

    /// <summary>Every parameter written after the deepest command, in order.</summary>
    public IReadOnlyList<string> Arguments => levels[^1].Arguments;

    /// <summary>What was written for the contract after them (<see cref="CommandNode.ContractArguments"/>): its values, in order.</summary>
    public IReadOnlyList<string> ContractValues => levels[^1].ContractValues;

    /// <summary>And its named fields, each with its value, in order.</summary>
    public IReadOnlyList<(string Name, string Value)> ContractFields => levels[^1].ContractFields;

    /// <summary>The value of this option as written, none when it is not.</summary>
    public string? Value(OptionModel option) => levels.Select(level => level.Values.GetValueOrDefault(option)).LastOrDefault(value => value is not null);

    /// <summary>Every value of an option that may be given several times, in the order written.</summary>
    public IReadOnlyList<string> Values(OptionModel option) => [.. levels.SelectMany(level => level.Repeated.GetValueOrDefault(option) ?? [])];

    /// <summary>The number of this option, none when it is not written.</summary>
    public int? Number(OptionModel option) => Value(option) is { } text ? ParseInt(text) : null;

    /// <summary>Whether this flag was given, and not as <c>=false</c>.</summary>
    public bool Flag(OptionModel option) => levels.Any(level => level.Flags.TryGetValue(option, out var on) && on);

    /// <summary>
    /// The refusals that come once every token is read, unless the help or the version is asked: for each command, the deepest
    /// first, the required options (none when a flag that answers alone is given, <see cref="OptionModel.Alone"/>), the required
    /// parameters (none when an option names them, <see cref="OptionModel.NamesParameters"/>; every one when a field of the contract is given, as it belongs to an operation), then what nothing takes.
    /// </summary>
    public string? Incomplete()
    {
        if (Asked)
        {
            return null;
        }
        foreach (var level in Enumerable.Reverse(levels))
        {
            var alone = level.Flags.Any(flag => flag.Key.Alone && flag.Value);
            var missing = level.Node.Options.Where(option => option.Required && !alone && !level.Values.ContainsKey(option)).ToList();
            if (missing.Count > 0)
            {
                Refusing = level.Node;
                return "Missing required option" + (missing.Count > 1 ? "s" : string.Empty) + ": " + string.Join(", ", missing.Select(option => "'" + option.Name + "=" + option.Parameter + "'"));
            }
            var named = level.Values.Keys.Any(option => option.NamesParameters);
            var absent = level.Node.Parameters.Skip(level.Arguments.Count).Where(parameter => (parameter.Required && !named) || level.ContractFields.Count > 0).ToList();
            if (absent.Count > 0)
            {
                Refusing = level.Node;
                return "Missing required parameter" + (absent.Count > 1 ? "s" : string.Empty) + ": " + string.Join(", ", absent.Select(parameter => "'" + parameter.Label + "'"));
            }
            if (level.Unmatched.Count > 0)
            {
                Refusing = level.Node;
                return Unmatched(level);
            }
        }
        return null;
    }

    public static ArgumentScan Of(CommandModel model, string[] tokens)
    {
        var scan = new ArgumentScan(model, tokens);
        scan.Read();
        scan.Refusing = scan.current.Node;
        return scan;
    }

    private void Read()
    {
        var index = 0;
        while (index < tokens.Length && Refusal is null)
        {
            index = Next(index) + 1;
        }
    }

    /// <summary>Reads the token at this index, and the value its option takes; answers the index of the last token read.</summary>
    private int Next(int index)
    {
        var token = tokens[index];
        if (separated && current.Node.ContractArguments is not null)
        {
            return ContractArgument(index);
        }
        if (separated)
        {
            current.Unmatched.Add((index, token));
            return index;
        }
        if (token == "--")
        {
            separated = true;
            return index;
        }
        if (current.Node.Child(token) is { } child)
        {
            current = new Level(child, index);
            levels.Add(current);
            return index;
        }
        return Token(index);
    }

    private static bool IsFlagName(CommandNode node, string token) =>
        token is "-h" or "--help" or "-V" or "--version" || node.Option(token) is { Kind: OptionKind.Flag };

    /// <summary>A flag, with or without a value (<c>--help=true</c>), or a cluster of short flags (<c>-hV</c>, <c>-hx</c>).</summary>
    private static bool IsFlagToken(CommandNode node, string token)
    {
        var equals = token.IndexOf('=', StringComparison.Ordinal);
        var written = equals < 0 ? token : token[..equals];
        return IsFlagName(node, written) || (equals < 0 && IsCluster(node, written));
    }

    /// <summary>
    /// A cluster of short flags; before the arguments of a contract, the two flags alone: any other word that starts so
    /// (<c>-hello</c>) is a value.
    /// </summary>
    private static bool IsCluster(CommandNode node, string written) =>
        node.ContractArguments is null ? written is ['-', 'h' or 'V', ..] : written is "-hV" or "-Vh";

    /// <summary>
    /// Whether the version is asked after every required parameter of a command that takes the arguments of a contract: it may be a
    /// field of the contract, and a version answered in place of the call would end as a call that was made.
    /// </summary>
    private bool IsVersionOrField(string token)
    {
        var node = current.Node;
        return node.ContractArguments is not null && current.Arguments.Count >= node.Parameters.Count(parameter => parameter.Required) && token.Split('=')[0] is "-V" or "--version" or "-hV" or "-Vh";
    }

    private int Token(int index)
    {
        var node = current.Node;
        var token = tokens[index];
        if (IsVersionOrField(token))
        {
            Refusal = "Option '" + token + "' is not taken here: write '--' before the arguments of the contract when it is one of them";
            return index;
        }
        if (IsFlagToken(node, token))
        {
            Refusal = Flags(token);
            return index;
        }
        var equals = token.IndexOf('=', StringComparison.Ordinal);
        var written = equals < 0 ? token : token[..equals];
        if (node.Option(written) is not { Kind: not OptionKind.Flag } valued)
        {
            if (node.ContractArguments is not null)
            {
                return ContractArgument(index);
            }
            if (current.Arguments.Count < node.Parameters.Count && !token.StartsWith('-'))
            {
                current.Arguments.Add(token);
                return index;
            }
            current.Unmatched.Add((index, token));
            return index;
        }
        var label = "'" + valued.Name + "'";
        if (!valued.Repeatable && current.Values.ContainsKey(valued))
        {
            Refusal = "option " + label + " (" + valued.Parameter + ") should be specified only once";
            return index;
        }
        string given;
        var next = index;
        if (equals >= 0)
        {
            given = token[(equals + 1)..];
        }
        else if (index + 1 >= tokens.Length)
        {
            Refusal = "Missing required parameter for option " + label + " (" + valued.Parameter + ")";
            return index;
        }
        else
        {
            given = tokens[index + 1];
            next = index + 1;
        }
        if (given == "--" || IsOption(node, given))
        {
            Refusal = "Expected parameter for option " + label + " but found '" + given + "'";
            return index;
        }
        if (valued.Kind == OptionKind.Number && !IsInt(given))
        {
            Refusal = "Invalid value for option " + label + ": '" + given + "' is not an int";
            return index;
        }
        if (valued.Choices is { } choices && !choices.Contains(given, StringComparer.OrdinalIgnoreCase))
        {
            Refusal = "Invalid value for option " + label + " (" + valued.Parameter + "): expected one of [" + string.Join(", ", choices) + "] (case-insensitive) but was '" + given + "'";
            return index;
        }
        current.Values[valued] = given;
        current.Repeated.TryAdd(valued, []);
        current.Repeated[valued].Add(given);
        return next;
    }

    /// <summary>
    /// A token of a command that takes the arguments of a contract: <c>--field value</c> or <c>--field=value</c>, a parameter of
    /// the command, else a value. A value that starts with <c>--</c> is written after <c>=</c>.
    /// </summary>
    private int ContractArgument(int index)
    {
        var token = tokens[index];
        if (!token.StartsWith("--", StringComparison.Ordinal) || token.Length == 2)
        {
            (current.Arguments.Count < current.Node.Parameters.Count ? current.Arguments : current.ContractValues).Add(token);
            return index;
        }
        var equals = token.IndexOf('=', StringComparison.Ordinal);
        if (equals >= 0)
        {
            current.ContractFields.Add((token[2..equals], token[(equals + 1)..]));
            return index;
        }
        if (index + 1 >= tokens.Length || tokens[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            Refusal = "Missing required parameter for option '" + token + "' (<value>)";
            return index;
        }
        current.ContractFields.Add((token[2..], tokens[index + 1]));
        return index + 1;
    }

    /// <summary>Whether the text is an int (<see cref="ParseInt"/>).</summary>
    private static bool IsInt(string text) => ParseInt(text) is not null;

    /// <summary>The int this text reads as: an optional sign, decimal digits of any script (Unicode category Nd),
    /// within the range of an int; none otherwise.</summary>
    internal static int? ParseInt(string text)
    {
        var digits = text.Length > 0 && text[0] is '+' or '-' ? text[1..] : text;
        if (digits.Length == 0 || !digits.All(character => char.GetUnicodeCategory(character) == UnicodeCategory.DecimalDigitNumber))
        {
            return null;
        }
        var ascii = (text.Length > digits.Length ? text[..1] : string.Empty) + string.Concat(digits.Select(character => CharUnicodeInfo.GetDecimalDigitValue(character).ToString(CultureInfo.InvariantCulture)));
        return int.TryParse(ascii, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number : null;
    }

    /// <summary>
    /// The flags a token holds: each leading <c>h</c> or <c>V</c> of a short cluster (the rest is left unmatched, which a help
    /// or a version request ignores), or the flag with its boolean value, an empty one read as true unless the flag allows something (<see cref="OptionModel.Allows"/>).
    /// </summary>
    private string? Flags(string token)
    {
        var node = current.Node;
        var equals = token.IndexOf('=', StringComparison.Ordinal);
        if (equals >= 0)
        {
            var option = Named(node, token[..equals]);
            var value = token[(equals + 1)..];
            var truth = (value.Length == 0 && !option.Allows) || value.Equals("true", StringComparison.OrdinalIgnoreCase);
            return !truth && !value.Equals("false", StringComparison.OrdinalIgnoreCase)
                ? "Invalid value for option '" + option.Name + "': '" + value + "' is not a boolean"
                : Flag(option, truth);
        }
        if (token.StartsWith("--", StringComparison.Ordinal) || node.Option(token) is not null)
        {
            return Flag(Named(node, token), true);
        }
        foreach (var letter in token[1..].TakeWhile(letter => letter is 'h' or 'V'))
        {
            if (Flag(Named(node, "-" + letter), true) is { } refusal)
            {
                return refusal;
            }
        }
        return null;
    }

    private static OptionModel Named(CommandNode node, string name) => node.Option(name)!;

    /// <summary>A flag the command knows is noted, or refused when it was already given.</summary>
    private string? Flag(OptionModel option, bool on)
    {
        if (current.Flags.ContainsKey(option))
        {
            return "option '" + option.Name + "' should be specified only once";
        }
        current.Flags[option] = on;
        return null;
    }

    private static bool IsOption(CommandNode node, string token) =>
        (IsFlagToken(node, token) && !token.Contains('=', StringComparison.Ordinal)) || node.Option(token) is not null;

    private static string Unmatched(Level level)
    {
        var quoted = string.Join(", ", level.Unmatched.Select(entry => "'" + entry.Token + "'"));
        if (level.Unmatched[0].Token is ['-', _, ..])
        {
            return level.Unmatched.Count == 1 ? "Unknown option: " + quoted : "Unknown options: " + quoted;
        }
        return level.Unmatched.Count == 1
            ? "Unmatched argument at index " + level.Unmatched[0].Index + ": " + quoted
            : "Unmatched arguments from index " + level.Unmatched[0].Index + ": " + quoted;
    }

    /// <summary>What was read for one command: the values of its options, its flags (and whether each is on), what nothing took.</summary>
    private sealed class Level(CommandNode node, int index)
    {
        public CommandNode Node { get; } = node;

        public int Index { get; } = index;

        public Dictionary<OptionModel, string> Values { get; } = [];

        public Dictionary<OptionModel, List<string>> Repeated { get; } = [];

        public Dictionary<OptionModel, bool> Flags { get; } = [];

        public List<(int Index, string Token)> Unmatched { get; } = [];

        /// <summary>The parameters the command takes, as written.</summary>
        public List<string> Arguments { get; } = [];

        public List<string> ContractValues { get; } = [];

        public List<(string Name, string Value)> ContractFields { get; } = [];
    }
}
