namespace Foundry.Application.Catalogue;

/// <summary>
/// A text of a contract written inline, in a line of Markdown that is not a fenced block (the name of an API and its notes
/// in an entry of the index): on one line, its line breaks and controls made spaces, and each character that could start
/// Markdown there (a link, an emphasis, code, a tag) escaped, so that it reads as the text it is, never as a link or an
/// instruction.
/// </summary>
internal static class MarkdownInline
{
    private const string Marks = "\\`*_[]()<>!#|";

    public static string Of(string text) => string.Concat(text.Select(Escaped));

    private static string Escaped(char character)
    {
        if (char.IsControl(character) || char.IsSeparator(character))
        {
            return " ";
        }

        return Marks.Contains(character, StringComparison.Ordinal) ? "\\" + character : character.ToString();
    }
}
