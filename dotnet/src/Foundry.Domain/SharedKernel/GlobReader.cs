namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Reads the tokens of a glob without braces, left to right: <c>**</c>, <c>*</c>, <c>?</c>, a character class
/// <c>[...]</c>, a character escaped by a backslash, any other character as itself. A class or an escape left open is
/// refused.
/// </summary>
internal sealed class GlobReader(string text)
{
    /// <summary>The reason given when a character class is not closed.</summary>
    public const string ClassNotClosed = "character-class-not-closed";

    /// <summary>The reason given when a backslash escapes nothing.</summary>
    public const string EscapeWithoutCharacter = "escape-without-character";

    private int position;

    public IReadOnlyList<IGlobToken> Tokens()
    {
        List<IGlobToken> tokens = [];
        while (position < text.Length)
        {
            tokens.Add(Next());
        }
        return tokens;
    }

    private IGlobToken Next()
    {
        var character = text[position++];
        if (character == '*')
        {
            return Star();
        }
        if (character == '?')
        {
            return GlobWildcard.OneCharacter;
        }
        if (character == '[')
        {
            return CharacterClass();
        }
        if (character == '\\')
        {
            return Escaped();
        }
        return new GlobLiteral(character);
    }

    private GlobWildcard Star()
    {
        var across = position < text.Length && text[position] == '*';
        position += across ? 1 : 0;
        return across ? GlobWildcard.AcrossFolders : GlobWildcard.InFolder;
    }

    private GlobCharacterClass CharacterClass()
    {
        var close = text.IndexOf(']', position);
        if (close == -1)
        {
            throw new ArgumentException(ClassNotClosed);
        }
        var body = text[position..close];
        position = close + 1;
        return GlobCharacterClass.Of(body);
    }

    private GlobLiteral Escaped()
    {
        if (position >= text.Length)
        {
            throw new ArgumentException(EscapeWithoutCharacter);
        }
        return new GlobLiteral(text[position++]);
    }
}
