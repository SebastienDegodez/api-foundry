using System.Text.RegularExpressions;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// A filter of Kiota, a pattern of the paths it generates (FR-401, EP-004-S04): an operation alone, its path then its method
/// (<c>/payments/{paymentId}/refunds#POST</c>), or a pattern a lock keeps (<c>/payments/**</c>). It is passed to Kiota as the
/// value of an option, so it is never blank and never starts as an option (<c>-</c>) or a response file (<c>@</c>) would.
/// </summary>
public sealed partial record OperationFilter
{
    public OperationFilter(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        if (string.IsNullOrWhiteSpace(pattern) || pattern[0] is '-' or '@')
        {
            // Stryker disable once String: the text of an exception
            throw new ArgumentException("A filter of Kiota is a pattern of paths, not an option: " + pattern, nameof(pattern));
        }
        Pattern = pattern;
    }

    /// <summary>The pattern as Kiota reads it: <c>/payments/{paymentId}/refunds#POST</c>.</summary>
    public string Pattern { get; }

    /// <summary>
    /// Whether it names the operation at this address, as Kiota reads a pattern: <c>*</c> stands for a segment of the path or a
    /// piece of one, <c>**</c> for any number of them, and what follows <c>#</c> lists the methods, every one without it or
    /// with none listed. The name of a parameter does not count: <c>/payments/{id}</c> names <c>/payments/{paymentId}</c>.
    /// </summary>
    internal bool Names(OperationAddress address)
    {
        var parts = Pattern.Split('#', 2);
        return Path(Unnamed(parts[0])).IsMatch(Unnamed(address.Path))
            && (string.IsNullOrWhiteSpace(parts.ElementAtOrDefault(1)) || parts[1].Split(',', StringSplitOptions.TrimEntries).Contains(address.Method, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Whether it holds a class of characters (<c>/[hx]ealth</c>), which Kiota alone reads: never judged gone from a contract.</summary>
    internal bool IsForKiotaAlone() => Pattern.Contains('[', StringComparison.Ordinal);

    /// <summary>The path with its parameters without their names.</summary>
    private static string Unnamed(string path) => Parameter().Replace(path, "{}");

    /// <summary>The pattern of the path; never backtracking, as a lock is a file anyone may write.</summary>
    private static Regex Path(string pattern) =>
        new(@"\A" + Wildcard().Replace(Regex.Escape(pattern), wildcard => Meaning(wildcard.Value)) + @"\z", RegexOptions.NonBacktracking);

    private static string Meaning(string wildcard) => wildcard switch
    {
        @"/\*\*/" => "/(?:.*/)?",
        @"\*\*" => ".*",
        @"\*" => "[^/]*",
        _ => "[^/]",
    };

    [GeneratedRegex(@"/\\\*\\\*/|\\\*\\\*|\\\*|\\\?", RegexOptions.CultureInvariant)]
    private static partial Regex Wildcard();

    [GeneratedRegex(@"\{[^{}/]*\}", RegexOptions.CultureInvariant)]
    private static partial Regex Parameter();
}
