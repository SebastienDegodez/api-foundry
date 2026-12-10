namespace Foundry.Domain.Design;

/// <summary>A position in a pattern that reads it character by character.</summary>
internal sealed class PatternCursor
{
    private readonly string pattern;
    private int position;

    internal PatternCursor(string pattern)
    {
        this.pattern = pattern;
    }

    internal bool AtEnd() => position >= pattern.Length;

    internal bool At(char expected) => !AtEnd() && pattern[position] == expected;

    /// <summary>Whether a range dash comes next: a <c>-</c> followed by a character other than the closing bracket of its class.</summary>
    internal bool AtRangeDash() => At('-') && pattern.AsSpan(position + 1) is [not ']', ..];

    /// <summary>The next character, read; refused at the end of the pattern.</summary>
    internal char Next()
    {
        // Stryker disable once Block,Statement : reading past the end raises an IndexOutOfRangeException, which PatternValues refuses the same way
        if (AtEnd())
        {
            throw new UnsupportedPatternException();
        }

        return pattern[position++];
    }

    /// <summary>Reads the expected character when it comes next.</summary>
    internal bool Skip(char expected)
    {
        var found = At(expected);
        position += found ? 1 : 0;
        return found;
    }

    /// <summary>Reads the expected text when it comes next.</summary>
    internal bool Skip(string expected)
    {
        var found = pattern.AsSpan(position).StartsWith(expected, StringComparison.Ordinal);
        position += found ? expected.Length : 0;
        return found;
    }

    internal void Expect(char expected)
    {
        // Stryker disable once Block,Statement : a group left open is no .NET regex, PatternValues.Finds refuses it the same way
        if (!Skip(expected))
        {
            throw new UnsupportedPatternException();
        }
    }

    /// <summary>The text up to the closing character, both read.</summary>
    internal string UpTo(char closing)
    {
        var close = pattern.IndexOf(closing, position);
        // Stryker disable once Block,Statement : slicing to -1 raises an ArgumentOutOfRangeException, which PatternValues refuses the same way
        if (close < 0)
        {
            throw new UnsupportedPatternException();
        }

        var text = pattern[position..close];
        position = close + 1;
        return text;
    }
}
