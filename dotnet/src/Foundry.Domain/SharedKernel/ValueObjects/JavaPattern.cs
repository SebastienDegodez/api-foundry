using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A user's pattern (an OpenAPI <c>pattern</c>) compiled with the meaning it has in Java: it is translated
/// (<see cref="JavaPatternTranslation"/>) and run by .NET, with a time limit so that a pattern that backtracks without
/// end finds nothing instead of freezing the design. A pattern text is translated once: the result (or its refusal) is kept
/// in a cache of at most <see cref="CacheLimit"/> entries, emptied when it is full.
/// </summary>
public sealed class JavaPattern
{
    private const int CacheLimit = 1024;

    private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(500);
    private static readonly ConcurrentDictionary<string, JavaPattern?> Known = new(StringComparer.Ordinal);

    private readonly Regex regex;

    private JavaPattern(Regex regex)
    {
        this.regex = regex;
    }

    /// <summary>The pattern compiled; none when Java would refuse it (<c>PatternSyntaxException</c>) or it cannot be translated.</summary>
    internal static JavaPattern? Compile(string pattern)
    {
        if (Known.TryGetValue(pattern, out var cached))
        {
            return cached;
        }

        var compiled = Translated(pattern);
        if (Known.Count >= CacheLimit)
        {
            Known.Clear();
        }

        Known[pattern] = compiled;
        return compiled;
    }

    private static JavaPattern? Translated(string pattern)
    {
        try
        {
            return new JavaPattern(new Regex(JavaPatternTranslation.Of(pattern), RegexOptions.CultureInvariant, MatchTimeout));
        }
        catch (Exception unreadable) when (unreadable is PatternSyntaxException or ArgumentException or FormatException or OverflowException or InsufficientExecutionStackException)
        {
            return null;
        }
    }

    /// <summary>
    /// The .NET regex of a Java pattern text written verbatim, for Java's <c>find</c> (and <c>replaceAll</c>); compiled by
    /// the caller once. The door of every context of the domain to the translation.
    /// </summary>
    public static Regex Finding(string java) => new(JavaPatternTranslation.Of(java), RegexOptions.CultureInvariant);

    /// <summary>The same for Java's <c>Matcher.matches</c>: the pattern must read the whole text.</summary>
    public static Regex Matching(string java) => Finding(@"\A(?:" + java + @")\z");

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
