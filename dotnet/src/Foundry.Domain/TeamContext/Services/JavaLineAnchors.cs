namespace Foundry.Domain.TeamContext;

/// <summary>
/// The line anchors of a Java <c>Pattern.MULTILINE</c> expressed for .NET, whose <c>^</c>, <c>$</c> and <c>.</c> know only
/// <c>\n</c>: Java also ends a line at <c>\r</c>, <c>\u0085</c>, <c>\u2028</c> and <c>\u2029</c>, reads <c>\r\n</c> as one
/// terminator, and never starts a line at the end of the input. They are used on a text, or on a region of it
/// (<c>Regex.Match(text, start, length)</c> reads the region as Java's anchoring bounds do).
/// </summary>
internal static class JavaLineAnchors
{
    /// <summary>Java <c>^</c> with <c>MULTILINE</c>: the start of the input, or after a line terminator that is not the end of the input.</summary>
    internal const string LineStart = @"(?:\A|(?<=[\n\u0085\u2028\u2029])|(?<=\r)(?!\n))(?!\z)";

    /// <summary>Java <c>$</c> with <c>MULTILINE</c>: before a line terminator (not between <c>\r</c> and <c>\n</c>), or at the end of the input.</summary>
    internal const string LineEnd = @"(?=[\r\u0085\u2028\u2029]|(?<!\r)\n|\z)";

    /// <summary>Java <c>.</c>: any character but a line terminator.</summary>
    internal const string AnyCharacter = @"[^\n\r\u0085\u2028\u2029]";

    /// <summary>Java <c>\s</c>, ASCII only.</summary>
    internal const string Space = @"[ \t\n\x0B\f\r]";

    /// <summary>Java <c>[^\s#]</c>.</summary>
    internal const string NotSpaceNorHash = @"[^ \t\n\x0B\f\r#]";
}
