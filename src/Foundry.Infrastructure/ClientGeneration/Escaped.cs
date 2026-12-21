using System.Globalization;
using System.Security;
using System.Text;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// A text a contract declares, written in a file of an SDK repository (EP-007) so that it stays a text where it lands: on one
/// line (every control character and line separator a space), then escaped for XML, an XML comment, a C# string or a C#
/// documentation comment.
/// </summary>
internal static class Escaped
{
    /// <summary>The text escaped as the placeholder names it: <c>line</c>, <c>xml</c>, <c>xmlComment</c>, <c>cs</c> or <c>doc</c>.</summary>
    public static string As(string escape, string text) => escape switch
    {
        "line" => Line(text),
        "xml" => Xml(text),
        "xmlComment" => XmlComment(text),
        "cs" => CSharp(text),
        "doc" => Doc(text),
        _ => throw new InvalidOperationException("No escape " + escape),
    };

    /// <summary>The text on one line: a control character or a line separator is a space.</summary>
    public static string Line(string text) =>
        string.Concat(text.Select(character => char.IsControl(character) || character is '\u2028' or '\u2029' ? ' ' : character));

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

    /// <summary>The content of a C# regular string literal: backslashes, quotes, control characters and line separators escaped.</summary>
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
