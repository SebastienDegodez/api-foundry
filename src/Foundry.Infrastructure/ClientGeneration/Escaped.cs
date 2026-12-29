using System.Globalization;
using System.Security;
using System.Text;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// A text a contract declares, written in a file of an SDK repository (EP-007) so that it stays a text where it lands: on one
/// line (every control character and line separator a space), then escaped for XML, an XML comment, a string of C#, Python or TOML, or a C#
/// documentation comment, or put in a Markdown code span.
/// </summary>
internal static class Escaped
{
    /// <summary>The text escaped as the placeholder names it: <c>line</c>, <c>xml</c>, <c>xmlComment</c>, <c>cs</c>, <c>py</c>, <c>toml</c>, <c>summary</c> (a string of TOML on one line), <c>java</c>, <c>javaLine</c> (a comment to the end of the line) or <c>doc</c>; or <c>code</c>, a Markdown code span.</summary>
    public static string As(string escape, string text) => escape switch
    {
        "line" => Line(text),
        "code" => Code(text),
        "xml" => Xml(text),
        "xmlComment" => XmlComment(text),
        "cs" or "py" or "toml" => CSharp(text),
        "summary" => CSharp(Line(text)),
        "java" => Java(text),
        "javaLine" => JavaLine(text),
        "doc" => Doc(text),
        _ => throw new InvalidOperationException("No escape " + escape),
    };

    /// <summary>The text on one line: a control character or a line separator is a space.</summary>
    public static string Line(string text) =>
        string.Concat(text.Select(character => char.IsControl(character) || character is '\u2028' or '\u2029' ? ' ' : character));

    /// <summary>
    /// The text in a Markdown code span that no backtick of its own closes, on one line, without the characters that show nothing or
    /// turn the direction of the text (a zero-width space, a right-to-left override); « ? » when nothing is left to show.
    /// </summary>
    public static string Code(string text)
    {
        var shown = string.Concat(Line(text).EnumerateRunes().Where(character => Rune.GetUnicodeCategory(character) != UnicodeCategory.Format)).Trim();
        var line = shown.Length == 0 ? "?" : shown;
        var fence = new string('`', 1 + line.Split(line.Where(character => character != '`').Distinct().ToArray()).Max(run => run.Length));
        var padding = line.StartsWith('`') || line.EndsWith('`') ? " " : string.Empty;
        return fence + padding + line + padding + fence;
    }

    /// <summary>The text of an XML element or attribute, on one line.</summary>
    public static string Xml(string text) => SecurityElement.Escape(Line(text));

    /// <summary>The text of an XML comment, on one line: never two hyphens in a row, never a hyphen at its end.</summary>
    public static string XmlComment(string text)
    {
        var comment = Line(text);
        while (comment.Contains("--", StringComparison.Ordinal))
        {
            comment = comment.Replace("--", "- -", StringComparison.Ordinal);
        }

        return comment.EndsWith('-') ? comment + " " : comment;
    }

    /// <summary>The text of a C# documentation comment: XML, on one line.</summary>
    public static string Doc(string text) => Xml(text);

    /// <summary>
    /// The text of a comment of Java to the end of its line: each backslash is doubled, as Java reads <c>\u000a</c> as the end of the line, in a comment too,
    /// but after another backslash.
    /// </summary>
    public static string JavaLine(string text) => Line(text).Replace("\\", "\\\\", StringComparison.Ordinal);

    /// <summary>The content of a string of Java: a control character is written in octal, as <c>\u000a</c> would end the line before the string is read.</summary>
    public static string Java(string text) => string.Concat(text.Select(character => character switch
    {
        '\\' => "\\\\",
        '"' => "\\\"",
        _ when char.IsControl(character) => "\\" + Convert.ToString(character, 8).PadLeft(3, '0'),
        _ => character.ToString(),
    }));

    /// <summary>The content of a string between double quotes of C#, of Python or of TOML, which spell alike: backslashes, quotes, control characters and line separators escaped.</summary>
    public static string CSharp(string text)
    {
        var literal = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            literal.Append(character switch
            {
                '\\' => "\\\\",
                '"' => "\\\"",
                _ when char.IsControl(character) || character is '\u2028' or '\u2029' => "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture),
                _ => character.ToString(),
            });
        }

        return literal.ToString();
    }
}
