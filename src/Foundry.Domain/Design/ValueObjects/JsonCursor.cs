using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A position in a JSON text that reads it token by token: a punctuation, a string, a whole value up to the comma or the
/// bracket that ends it.
/// </summary>
internal sealed class JsonCursor
{
    private const string Opening = "{[";
    private const string Closing = "}]";
    private const string ValueEnds = ",}]";

    private readonly string json;
    private int position;

    internal JsonCursor(string json)
    {
        this.json = json;
    }

    /// <summary>Skips the expected punctuation, after any space, when it comes next.</summary>
    internal bool Next(char expected)
    {
        SkipSpaces();
        var found = position < json.Length && json[position] == expected;
        position += found ? 1 : 0;
        return found;
    }

    /// <summary>The string that starts here, quotes and escapes kept.</summary>
    internal string ReadString()
    {
        SkipSpaces();
        var start = position;
        SkipString();
        return json[start..position];
    }

    /// <summary>The JSON text of the value that starts here, up to its end.</summary>
    internal string ReadValue()
    {
        // Stryker disable once Statement : leading spaces are consumed as part of the value at depth 0, then removed by PlainText.Strip, which reads the same IsSpace
        SkipSpaces();
        var start = position;
        var depth = 0;
        while (InsideValue(depth))
        {
            depth += Consume();
        }

        return json[start..position].Trim();
    }

    private bool InsideValue(int depth) =>
        position < json.Length && (depth > 0 || !ValueEnds.Contains(json[position], StringComparison.Ordinal));

    /// <summary>Moves past one character or one string; how much deeper it goes.</summary>
    private int Consume()
    {
        var character = json[position];
        if (character == '"')
        {
            SkipString();
            return 0;
        }

        position++;
        return DepthChange(character);
    }

    private static int DepthChange(char character)
    {
        if (Opening.Contains(character, StringComparison.Ordinal))
        {
            return 1;
        }

        return Closing.Contains(character, StringComparison.Ordinal) ? -1 : 0;
    }

    private void SkipString()
    {
        position++;
        while (position < json.Length && json[position] != '"')
        {
            position += json[position] == '\\' ? 2 : 1;
        }

        position++;
    }

    private void SkipSpaces()
    {
        while (position < json.Length && char.IsWhiteSpace(json[position]))
        {
            position++;
        }
    }
}
