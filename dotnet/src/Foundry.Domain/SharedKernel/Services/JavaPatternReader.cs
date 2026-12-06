using System.Runtime.CompilerServices;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Reads the text of a Java pattern from the place reached by its translation. In comments mode (<c>(?x)</c>) white
/// space and <c>#</c> comments are skipped before every read, but not after a backslash. A change of mode is another
/// reader on the same position (<see cref="WithComments"/>): the reader itself holds no state of its own.
/// </summary>
internal sealed class JavaPatternReader
{
    /// <summary>How many groups and classes may be open at once.</summary>
    internal const int MaximumDepth = PatternPosition.MaximumDepth;

    private readonly PatternText text;
    private readonly PatternPosition position;

    internal JavaPatternReader(string text)
        : this(new PatternText(text, false), new PatternPosition())
    {
    }

    private JavaPatternReader(PatternText text, PatternPosition position)
    {
        this.text = text;
        this.position = position;
    }

    /// <summary>Whether white space and comments are skipped (<c>(?x)</c>).</summary>
    internal bool IgnoresComments => text.IgnoresComments;

    internal bool AtEnd => Position() >= text.Length;

    /// <summary>A reader on the same position that skips white space and comments, or not.</summary>
    internal JavaPatternReader WithComments(bool ignored) => ignored == text.IgnoresComments ? this : new JavaPatternReader(text.WithComments(ignored), position);

    internal bool At(char expected) => !AtEnd && text[position.Place] == expected;

    internal bool At(string expected) => text.StartsWith(Position(), expected);

    /// <summary>The character <paramref name="ahead"/> characters on, none past the end.</summary>
    internal char? Peek(int ahead) => Position() + ahead < text.Length ? text[position.Place + ahead] : null;

    /// <summary>The next character, read; a pattern that stops here is refused.</summary>
    internal char Next() => AtEnd ? throw new PatternSyntaxException() : text[position.Advance(1)];

    /// <summary>The character after a backslash, read as it is (white space and <c>#</c> are not skipped).</summary>
    internal char NextEscaped() => position.Place < text.Length ? text[position.Advance(1)] : throw new PatternSyntaxException();

    internal bool Skip(char expected)
    {
        var found = At(expected);
        position.Advance(found ? 1 : 0);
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
        var start = position.Place;
        var taken = start + count <= text.Length ? text.Text.Substring(start, count) : throw new PatternSyntaxException();
        position.Advance(count);
        return taken;
    }

    /// <summary>The characters that satisfy the predicate, read.</summary>
    internal string TakeWhile(Func<char, bool> predicate)
    {
        var start = position.Place;
        var end = text.End(start, predicate);
        position.MoveTo(end);
        return text.Text[start..end];
    }

    /// <summary>The text up to the closing character, both read; a pattern without it is refused.</summary>
    internal string UpTo(char closing)
    {
        var start = position.Place;
        var close = text.Text.IndexOf(closing, start);
        var taken = close < 0 ? throw new PatternSyntaxException() : text.Text[start..close];
        position.MoveTo(close + 1);
        return taken;
    }

    /// <summary>A group or a class is opened: refused when too many are open, or when the stack of the thread is short.</summary>
    internal void Enter()
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();
        position.Enter();
    }

    /// <summary>The group or class opened last is closed.</summary>
    internal void Leave() => position.Leave();

    /// <summary>The place of the next character, after the white space and comments of the comments mode.</summary>
    private int Position()
    {
        var settled = text.Settled(position.Place);
        position.MoveTo(settled);
        return settled;
    }
}
