using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A text that matches a declared pattern (<c>ORD-104233</c> for <c>^ORD-[0-9]{6}$</c>, PRD §9). Reads the common part of the
/// regular expressions (<see cref="PatternParser"/>); anything else (look-around, back-reference, <c>\b</c>, <c>\p</c>)
/// gives no value, as does a text the pattern would not find.
/// </summary>
internal static class PatternValues
{
    /// <summary>A text the pattern matches, drawn from the draws; null when the pattern is not read or the text is not found by it.</summary>
    internal static string? Matching(string pattern, IDraws draws)
    {
        try
        {
            var text = new StringBuilder();
            new PatternParser(new PatternCursor(pattern), draws).Parse().Write(text);
            return Finds(pattern, text.ToString()) ? text.ToString() : null;
        }
        catch (Exception unsupported) when (unsupported is UnsupportedPatternException or ArgumentException or FormatException or OverflowException or IndexOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether the pattern finds the text, the pattern read as Java reads it (<see cref="JavaPattern"/>). A pattern Java
    /// refuses (<c>PatternSyntaxException</c>) is a refusal.
    /// </summary>
    private static bool Finds(string pattern, string text) =>
        JavaPattern.Compile(pattern)?.Finds(text) ?? throw new UnsupportedPatternException();
}
