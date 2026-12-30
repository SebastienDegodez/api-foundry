using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The numbers a message or an enumeration reserves, first-class collection of ranges: <c>4</c>, <c>10 to 12</c>; in order, none over another.</summary>
public sealed class ReservedNumbers
{
    private const string To = " to ";

    private readonly List<(long First, long Last)> ranges;

    private ReservedNumbers(List<(long First, long Last)> ranges) => this.ranges = ranges;

    /// <summary>These numbers, each range as a <c>.proto</c> file writes it.</summary>
    public static ReservedNumbers Of(IEnumerable<string> written) => Joined(written.Select(Range));

    /// <summary>Each range as a file would write it, two that touch as one: the same numbers are always written alike.</summary>
    public ValueList<string> Written() => [.. ranges.Select(range => Written(range.First, range.Last))];

    internal bool Hold(long number)
    {
        var place = ranges.BinarySearch((number, long.MaxValue));
        return place < 0 && ~place > 0 && ranges[~place - 1].Last >= number;
    }

    /// <summary>These numbers but those the other ones reserve and those in use, each range as a file would write it.</summary>
    internal ValueList<string> Except(ReservedNumbers others, IEnumerable<long> used)
    {
        var kept = Joined(others.ranges.Concat(used.Select(number => (number, number)))).ranges;
        List<string> left = [];
        var next = 0;
        foreach (var (first, last) in ranges)
        {
            next = Leave(left, kept, next, (first, last));
        }

        return [.. left];
    }

    /// <summary>Adds what the ones kept, from this one on, leave of this range; gives the first of them that may cover the next range.</summary>
    private static int Leave(List<string> left, List<(long First, long Last)> kept, int next, (long First, long Last) range)
    {
        var from = range.First;
        for (; next < kept.Count && kept[next].Last <= range.Last; next++)
        {
            Add(left, from, kept[next].First - 1);
            from = Math.Max(from, kept[next].Last + 1);
        }

        Add(left, from, next < kept.Count ? Math.Min(range.Last, kept[next].First - 1) : range.Last);
        return next;
    }

    private static void Add(List<string> left, long first, long last)
    {
        if (first <= last)
        {
            left.Add(Written(first, last));
        }
    }

    private static string Written(long first, long last) => first == last ? Text(first) : Text(first) + To + Text(last);

    private static ReservedNumbers Joined(IEnumerable<(long First, long Last)> ranges)
    {
        List<(long First, long Last)> joined = [];
        foreach (var range in ranges.Order())
        {
            Join(joined, range);
        }

        return new ReservedNumbers(joined);
    }

    private static void Join(List<(long First, long Last)> joined, (long First, long Last) range)
    {
        if (joined.Count == 0 || joined[^1].Last < range.First - 1)
        {
            joined.Add(range);
            return;
        }

        joined[^1] = (joined[^1].First, Math.Max(joined[^1].Last, range.Last));
    }

    private static (long First, long Last) Range(string written) => written.Split(To) is [var first, var last] ? (Number(first), Number(last)) : (Number(written), Number(written));

    private static long Number(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static string Text(long number) => number.ToString(CultureInfo.InvariantCulture);
}
