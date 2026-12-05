using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// A user's pattern (an OpenAPI <c>pattern</c>) compiled with the meaning it has in Java: it is translated
/// (<see cref="JavaPatternTranslation"/>) and run by .NET, with a time limit so that a pattern that backtracks without
/// end finds nothing instead of freezing the design.
/// </summary>
internal sealed class JavaPattern
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(2);

    private readonly Regex regex;

    private JavaPattern(Regex regex)
    {
        this.regex = regex;
    }

    /// <summary>The pattern compiled; none when Java would refuse it (<c>PatternSyntaxException</c>) or it cannot be translated.</summary>
    internal static JavaPattern? Compile(string pattern)
    {
        try
        {
            return new JavaPattern(new Regex(JavaPatternTranslation.Of(pattern), RegexOptions.CultureInvariant, MatchTimeout));
        }
        catch (Exception unreadable) when (unreadable is PatternSyntaxException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Java <c>Matcher.find</c>: whether the pattern matches somewhere in the text; false when the time limit is spent.</summary>
    internal bool Finds(string text)
    {
        try
        {
            return regex.IsMatch(text);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }
}
