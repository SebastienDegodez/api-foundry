namespace Foundry.Domain.SharedKernel;

/// <summary>
/// One alternative of a <see cref="ContractFilePattern"/>, its braces expanded, as tokens. It matches a path by
/// following every token the path may have reached so far at once, never by backtracking: the cost is the length of the
/// path times the number of tokens, whatever the wildcards.
/// </summary>
internal sealed class FileGlob(IEnumerable<IGlobToken> tokens)
{
    /// <summary>The reason given when a group <c>{a,b}</c> is not closed or holds a group.</summary>
    public const string GroupNotClosed = "glob-group-not-closed";

    /// <summary>The reason given when a pattern stands for more globs than its limit.</summary>
    public const string TooManyAlternatives = "glob-too-many-alternatives";

    private readonly IReadOnlyList<IGlobToken> tokens = [.. tokens];

    /// <summary>
    /// The globs a pattern stands for, one per choice of its groups <c>{a,b}</c>, at most <c>limit</c>. A group left
    /// open, a group in a group, too many choices, or a token <see cref="GlobReader"/> refuses, is an
    /// <see cref="ArgumentException"/>.
    /// </summary>
    public static IReadOnlyList<FileGlob> Of(string pattern, int limit) =>
        [.. Alternatives(pattern, limit).Select(alternative => new FileGlob(new GlobReader(alternative).Tokens()))];

    public bool Matches(string path)
    {
        var reached = Closure(Start());
        for (var index = 0; index < path.Length && reached.Contains(true); index++)
        {
            reached = Closure(Step(reached, path[index]));
        }
        return reached[tokens.Count];
    }

    private bool[] Start()
    {
        var start = new bool[tokens.Count + 1];
        start[0] = true;
        return start;
    }

    private bool[] Step(bool[] reached, char character)
    {
        var next = new bool[tokens.Count + 1];
        foreach (var state in Enumerable.Range(0, tokens.Count).Where(state => reached[state] && tokens[state].Accepts(character)))
        {
            next[tokens[state].Repeats ? state : state + 1] = true;
        }
        return next;
    }

    /// <summary>A wildcard that repeats may also match nothing: the token after it is reached too.</summary>
    private bool[] Closure(bool[] reached)
    {
        foreach (var state in Enumerable.Range(0, tokens.Count).Where(state => reached[state] && tokens[state].Repeats))
        {
            reached[state + 1] = true;
        }
        return reached;
    }

    private static IReadOnlyList<string> Alternatives(string text, int limit)
    {
        var open = text.IndexOf('{');
        if (open < 0)
        {
            return [text];
        }
        var close = text.IndexOf('}', open);
        if (close == -1 || text[(open + 1)..close].Contains('{'))
        {
            throw new ArgumentException(GroupNotClosed);
        }
        var rests = Alternatives(text[(close + 1)..], limit);
        var choices = text[(open + 1)..close].Split(',');
        if ((long)choices.Length * rests.Count > limit)
        {
            throw new ArgumentException(TooManyAlternatives);
        }
        var head = text[..open];
        return [.. choices.SelectMany(choice => rests.Select(rest => head + choice + rest))];
    }
}
