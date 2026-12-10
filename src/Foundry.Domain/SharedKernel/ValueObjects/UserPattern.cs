using System.Text.RegularExpressions;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A regular expression a user wrote (an OpenAPI <c>pattern</c>, a team's step pattern), read with the .NET syntax. It runs
/// without backtracking (<see cref="RegexOptions.NonBacktracking"/>, linear in the text) whenever the pattern allows it, and
/// with backtracking otherwise (look-around, back-reference, atomic group); both within <see cref="MatchTimeout"/>, so that
/// an untrusted pattern never freezes the design.
/// </summary>
public sealed class UserPattern
{
    /// <summary>The time a match of a user's pattern may take; past it, the match is abandoned.</summary>
    internal static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(500);

    private readonly Regex regex;

    private UserPattern(Regex regex)
    {
        this.regex = regex;
    }

    /// <summary>
    /// The regular expression of a pattern: without backtracking when it can be, with backtracking otherwise; refused as
    /// unreadable when it is not a regular expression.
    /// </summary>
    internal static Regex Regex(string pattern)
    {
        try
        {
            return new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, MatchTimeout);
        }
        catch (NotSupportedException)
        {
            return new Regex(pattern, RegexOptions.CultureInvariant, MatchTimeout);
        }
    }

    /// <summary>The pattern compiled; none when .NET does not read it as a regular expression.</summary>
    internal static UserPattern? Compile(string pattern)
    {
        try
        {
            return new UserPattern(Regex(pattern));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Whether the pattern matches somewhere in the text; false when the time limit is spent.</summary>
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
