namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The words of one <c>.proto</c> file, one at a time, without its comments: a name with its dots or a number, a text between quotes, a
/// sign. A text or a comment left open is no word of the file: its first character is given as a sign, which no statement starts with.
/// </summary>
internal sealed class ProtoTokens(string text)
{
    private int position;

    /// <summary>The next word, the empty one at the end of the file.</summary>
    internal ProtoToken Next()
    {
        SkipComments();
        if (position >= text.Length)
        {
            return ProtoToken.End;
        }

        var start = position;
        var first = text[position++];
        if (first is '"' or '\'')
        {
            return Quoted(first);
        }

        while (IsOfName(first) && position < text.Length && IsOfName(text[position]))
        {
            position++;
        }

        return new ProtoToken(IsOfName(first) ? ProtoWord.Name : ProtoWord.Sign, text[start..position]);
    }

    private static bool IsOfName(char character) => char.IsAsciiLetterOrDigit(character) || character is '_' or '.';

    private ProtoToken Quoted(char quote)
    {
        var start = position;
        while (position < text.Length && text[position] != quote)
        {
            position += text[position] == '\\' ? 2 : 1;
        }

        var end = position++;
        return end < text.Length ? new ProtoToken(ProtoWord.Quoted, text[start..end]) : new ProtoToken(ProtoWord.Sign, text[(start - 1)..start]);
    }

    private void SkipComments()
    {
        while (position < text.Length)
        {
            if (char.IsWhiteSpace(text[position]))
            {
                position++;
            }
            else if (IsAt("//"))
            {
                position = AfterLine();
            }
            else if (IsAt("/*") && text.IndexOf("*/", position + 2, StringComparison.Ordinal) is >= 0 and var close)
            {
                position = close + 2;
            }
            else
            {
                return;
            }
        }
    }

    private bool IsAt(string start) => string.CompareOrdinal(text, position, start, 0, start.Length) == 0;

    /// <summary>The place after the next end of line; the end of the file without one.</summary>
    private int AfterLine() => text.IndexOf('\n', position) is >= 0 and var found ? found + 1 : text.Length;
}

/// <summary>What a word of a <c>.proto</c> file is.</summary>
internal enum ProtoWord
{
    End,
    Name,
    Quoted,
    Sign,
}

/// <summary>One word of a <c>.proto</c> file.</summary>
internal readonly record struct ProtoToken(ProtoWord Word, string Text)
{
    internal static ProtoToken End { get; } = new(ProtoWord.End, string.Empty);

    /// <summary>Whether it is this sign.</summary>
    internal bool Is(char sign) => Word is ProtoWord.Sign && Text[0] == sign;
}
