namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The text of a Java pattern as it is read in one mode: in comments mode (<c>(?x)</c>) white space and <c>#</c>
/// comments are skipped before every read. Immutable: a change of mode is another text.
/// </summary>
internal sealed record PatternText(string Text, bool IgnoresComments)
{
    internal int Length => Text.Length;

    internal char this[int position] => Text[position];

    internal PatternText WithComments(bool ignored) => this with { IgnoresComments = ignored };

    /// <summary>Whether <paramref name="expected"/> is written at <paramref name="position"/>.</summary>
    internal bool StartsWith(int position, string expected) => Text.AsSpan(position).StartsWith(expected, StringComparison.Ordinal);

    /// <summary>The place of the next character read from <paramref name="from"/>: after the white space and comments of the comments mode.</summary>
    internal int Settled(int from)
    {
        var settled = from;
        var next = IgnoresComments ? Past(settled) : settled;
        while (next != settled)
        {
            settled = next;
            next = Past(settled);
        }

        return settled;
    }

    /// <summary>The end of the run of characters, from <paramref name="from"/>, that satisfy the predicate.</summary>
    internal int End(int from, Func<char, bool> predicate)
    {
        var end = from;
        while (end < Text.Length && predicate(Text[end]))
        {
            end++;
        }

        return end;
    }

    /// <summary>The place after the white space, then after one comment (up to its line terminator), from <paramref name="from"/>.</summary>
    private int Past(int from)
    {
        var spaces = End(from, character => character is ' ' or '\t' or '\n' or '\u000B' or '\f' or '\r');
        return spaces < Text.Length && Text[spaces] == '#' ? End(spaces, character => character is not ('\n' or '\r' or '\u0085' or '\u2028' or '\u2029')) : spaces;
    }
}
