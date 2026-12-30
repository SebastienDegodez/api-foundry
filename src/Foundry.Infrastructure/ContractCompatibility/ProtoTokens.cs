namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The words of one <c>.proto</c> file, one at a time, without its comments: a name with its dots or a number, a text between quotes, a
/// sign. A text left open ends with the file, as an empty word does.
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

        var end = Math.Min(position, text.Length);
        position = end + 1;
        return end < text.Length ? new ProtoToken(ProtoWord.Quoted, text[start..end]) : ProtoToken.End;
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
                position = After("\n");
            }
            else if (IsAt("/*"))
            {
                position += 2;
                position = After("*/");
            }
            else
            {
                return;
            }
        }
    }

    private bool IsAt(string start) => string.CompareOrdinal(text, position, start, 0, start.Length) == 0;

    /// <summary>The place after the next one of these characters; the end of the file without one.</summary>
    private int After(string end) => text.IndexOf(end, position, StringComparison.Ordinal) is >= 0 and var found ? found + end.Length : text.Length;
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
