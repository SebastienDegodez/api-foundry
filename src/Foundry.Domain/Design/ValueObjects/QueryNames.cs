using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The distinct names of a query, in the order they appear, read once pair by pair (<see cref="QueryPairs"/>, the one
/// reading of a query) (§11 Données): at most <see cref="Read"/> per call, each name past them counted unread; a name is
/// percent-decoded leniently, but a raw name longer than <see cref="LongestRaw"/> characters is kept as written. Values
/// are never decoded nor kept.
/// </summary>
internal sealed record QueryNames(ValueList<string> Names, int Unread)
{
    internal const int Read = 64;
    internal const int LongestRaw = 384;

    internal static QueryNames Of(string query)
    {
        var names = new List<string>();
        var raw = new List<string>();
        QueryPairs.ForEach(query, (name, _) => raw.Add(name));
        int unread = raw.Sum(name => UnreadName(Name(name), names));
        return new QueryNames([.. names], unread);
    }

    /// <summary>
    /// The name of the parameter a query name gives a value to: itself, or the name before its brackets
    /// (<c>filter[status]</c> → <c>filter</c>), as <c>([^\[\]]++)(?:\[[^\[\]]*+\])++</c> reads a whole name.
    /// </summary>
    internal static string Parameter(string name)
    {
        int opening = name.IndexOf('[', StringComparison.Ordinal);
        bool bracketed = opening > 0 && !name[..opening].Contains(']', StringComparison.Ordinal) && Groups(name[opening..]);
        return bracketed ? name[..opening] : name;
    }

    /// <summary>One <c>[...]</c> or more, nothing else, no bracket inside one.</summary>
    private static bool Groups(string brackets)
    {
        int depth = 0;
        foreach (char character in brackets)
        {
            depth = Next(depth, character);
        }

        return depth == 0 && brackets.EndsWith(']');
    }

    /// <summary>0 outside a group, 1 inside one; -1 once a bracket is out of place or text stands between groups.</summary>
    private static int Next(int depth, char character) => (depth, character) switch
    {
        (-1, _) => -1,
        (0, '[') => 1,
        (1, ']') => 0,
        (1, '[') => -1,
        (1, _) => 1,
        _ => -1,
    };

    private static string Name(string raw) => raw.Length > LongestRaw ? raw : PercentDecoding.Query(raw);

    /// <summary>1 when the name is new and past the names read, 0 otherwise; a new name is kept while there is room.</summary>
    private static int UnreadName(string name, List<string> names)
    {
        if (string.IsNullOrWhiteSpace(name) || names.Contains(name))
        {
            return 0;
        }

        if (names.Count >= Read)
        {
            return 1;
        }

        names.Add(name);
        return 0;
    }
}
