namespace Foundry.Domain.Design;

/// <summary>The text of a Java pattern and the place reached in it while it is translated.</summary>
internal sealed class JavaPatternReader
{
    private readonly string text;
    private int position;

    internal JavaPatternReader(string text)
    {
        this.text = text;
    }

    internal bool AtEnd => position >= text.Length;

    internal bool At(char expected) => !AtEnd && text[position] == expected;

    internal bool At(string expected) => text.AsSpan(position).StartsWith(expected, StringComparison.Ordinal);

    /// <summary>The character <paramref name="ahead"/> characters on, none past the end.</summary>
    internal char? Peek(int ahead) => position + ahead < text.Length ? text[position + ahead] : null;

    /// <summary>The next character, read; a pattern that stops here is refused.</summary>
    internal char Next() => AtEnd ? throw new PatternSyntaxException() : text[position++];

    internal bool Skip(char expected)
    {
        var found = At(expected);
        position += found ? 1 : 0;
        return found;
    }

    internal void Expect(char expected)
    {
        if (!Skip(expected))
        {
            throw new PatternSyntaxException();
        }
    }

    /// <summary>The next <paramref name="count"/> characters, read; a pattern that stops before is refused.</summary>
    internal string Take(int count)
    {
        var taken = position + count <= text.Length ? text.Substring(position, count) : throw new PatternSyntaxException();
        position += count;
        return taken;
    }

    /// <summary>The characters that satisfy the predicate, read.</summary>
    internal string TakeWhile(Func<char, bool> predicate)
    {
        var taken = string.Concat(text.Skip(position).TakeWhile(predicate));
        position += taken.Length;
        return taken;
    }

    /// <summary>The text up to the closing character, both read; a pattern without it is refused.</summary>
    internal string UpTo(char closing)
    {
        var close = text.IndexOf(closing, position);
        var taken = close < 0 ? throw new PatternSyntaxException() : text[position..close];
        position = close + 1;
        return taken;
    }
}
