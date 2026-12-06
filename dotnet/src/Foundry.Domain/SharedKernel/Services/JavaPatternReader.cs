using System.Runtime.CompilerServices;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The text of a Java pattern and the place reached in it while it is translated. In comments mode (<c>(?x)</c>) white
/// space and <c>#</c> comments are skipped before every read, but not after a backslash. A pattern nested deeper than
/// <see cref="MaximumDepth"/> is refused (the translation recurses once per level).
/// </summary>
internal sealed class JavaPatternReader
{
    /// <summary>How many groups and classes may be open at once.</summary>
    internal const int MaximumDepth = 100;

    private readonly PatternSource source;
    private readonly Place place = new();

    internal JavaPatternReader(string text)
    {
        source = new PatternSource(text);
    }

    /// <summary>Whether white space and comments are skipped (<c>(?x)</c>).</summary>
    internal bool IgnoresComments
    {
        get => source.IgnoresComments;
        set => source.IgnoresComments = value;
    }

    internal bool AtEnd => Position() >= source.Text.Length;

    internal bool At(char expected) => !AtEnd && source.Text[place.Position] == expected;

    internal bool At(string expected) => source.Text.AsSpan(Position()).StartsWith(expected, StringComparison.Ordinal);

    /// <summary>The character <paramref name="ahead"/> characters on, none past the end.</summary>
    internal char? Peek(int ahead) => Position() + ahead < source.Text.Length ? source.Text[place.Position + ahead] : null;

    /// <summary>The next character, read; a pattern that stops here is refused.</summary>
    internal char Next() => AtEnd ? throw new PatternSyntaxException() : source.Text[place.Position++];

    /// <summary>The character after a backslash, read as it is (white space and <c>#</c> are not skipped).</summary>
    internal char NextEscaped() => place.Position < source.Text.Length ? source.Text[place.Position++] : throw new PatternSyntaxException();

    internal bool Skip(char expected)
    {
        var found = At(expected);
        place.Position += found ? 1 : 0;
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
        var taken = place.Position + count <= source.Text.Length ? source.Text.Substring(place.Position, count) : throw new PatternSyntaxException();
        place.Position += count;
        return taken;
    }

    /// <summary>The characters that satisfy the predicate, read.</summary>
    internal string TakeWhile(Func<char, bool> predicate)
    {
        var end = place.Position;
        while (end < source.Text.Length && predicate(source.Text[end]))
        {
            end++;
        }

        var taken = source.Text[place.Position..end];
        place.Position = end;
        return taken;
    }

    /// <summary>The text up to the closing character, both read; a pattern without it is refused.</summary>
    internal string UpTo(char closing)
    {
        var close = source.Text.IndexOf(closing, place.Position);
        var taken = close < 0 ? throw new PatternSyntaxException() : source.Text[place.Position..close];
        place.Position = close + 1;
        return taken;
    }

    /// <summary>A group or a class is opened: refused when too many are open, or when the stack of the thread is short.</summary>
    internal void Enter()
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();
        place.Depth++;
        if (place.Depth > MaximumDepth)
        {
            throw new PatternSyntaxException();
        }
    }

    /// <summary>The group or class opened last is closed.</summary>
    internal void Leave() => place.Depth--;

    /// <summary>The place of the next character, after the white space and comments of the comments mode.</summary>
    private int Position()
    {
        var settled = place.Position;
        var next = source.IgnoresComments ? Past(settled) : settled;
        while (next != settled)
        {
            settled = next;
            next = Past(settled);
        }

        place.Position = settled;
        return settled;
    }

    /// <summary>The place after the white space, then after one comment (up to its line terminator), from <paramref name="from"/>.</summary>
    private int Past(int from)
    {
        var spaces = End(from, character => character is ' ' or '\t' or '\n' or '\u000B' or '\f' or '\r');
        return spaces < source.Text.Length && source.Text[spaces] == '#' ? End(spaces, character => character is not ('\n' or '\r' or '\u0085' or '\u2028' or '\u2029')) : spaces;
    }

    private int End(int from, Func<char, bool> predicate)
    {
        var end = from;
        while (end < source.Text.Length && predicate(source.Text[end]))
        {
            end++;
        }

        return end;
    }

    private sealed class PatternSource(string text)
    {
        internal string Text { get; } = text;

        internal bool IgnoresComments { get; set; }
    }

    private sealed class Place
    {
        internal int Position { get; set; }

        internal int Depth { get; set; }
    }
}
