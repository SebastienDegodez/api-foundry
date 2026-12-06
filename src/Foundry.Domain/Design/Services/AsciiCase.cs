namespace Foundry.Domain.Design;

/// <summary>
/// A Java <c>CASE_INSENSITIVE</c> or <c>(?i)</c> expression folds ASCII letters only, where .NET's
/// <c>IgnoreCase</c> folds Unicode (the Kelvin sign matches <c>k</c>): such an expression is written in lower case and
/// run on the text with its ASCII letters lowered, which keeps every index.
/// </summary>
internal static class AsciiCase
{
    /// <summary>The text with <c>A</c>-<c>Z</c> lowered, every other character as it is.</summary>
    internal static string Lowered(string text) =>
        string.Create(text.Length, text, static (span, source) =>
        {
            source.AsSpan().CopyTo(span);
            foreach (ref char character in span)
            {
                character = char.IsAsciiLetterUpper(character) ? (char)(character | 0x20) : character;
            }
        });
}
