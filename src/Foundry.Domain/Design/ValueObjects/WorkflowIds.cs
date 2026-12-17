using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The ids already taken by the workflows of one request, and the next one free for a name: in ASCII, lower case, at
/// most <see cref="LongestId"/> characters with its rank, <c>-2</c>, <c>-3</c>… when taken (E3.3). The ids that start
/// with <see cref="Traffic"/> are the journeys' alone: a scenario's or a lifecycle's name that would start so starts
/// with <c>traffic_</c>, so that no two workflows, built from traffic or not, ever share a file.
/// </summary>
internal sealed partial class WorkflowIds
{
    internal const int LongestId = 64;
    internal const string Traffic = "traffic-";

    private const string OutsideTraffic = "traffic_";

    private readonly HashSet<string> taken;
    private readonly string unnamed;

    internal WorkflowIds(IEnumerable<string> taken, string unnamed)
    {
        this.taken = [.. taken];
        this.unnamed = unnamed;
    }

    /// <summary>The id of a scenario's or a lifecycle's workflow, never a journey's.</summary>
    internal WorkflowId Next(string name)
    {
        var baseName = Ascii(name);
        return Free(baseName.StartsWith(Traffic, StringComparison.Ordinal) ? OutsideTraffic + baseName[Traffic.Length..] : baseName);
    }

    /// <summary>The id of a journey's workflow: <see cref="Traffic"/> and its name.</summary>
    internal WorkflowId Journey(string name) => Free(Traffic + Ascii(name));

    private static string Ascii(string name) =>
        Outer().Replace(Outside().Replace(name.ToLowerInvariant(), "-"), "");

    /// <summary>
    /// The first id free for this base, the base cut before its rank so that the id keeps both within
    /// <see cref="LongestId"/> characters.
    /// </summary>
    private WorkflowId Free(string ascii)
    {
        var baseName = ascii.Length == 0 || ascii == Traffic ? ascii + unnamed : ascii;
        var rank = 1;
        var id = Cut(baseName, LongestId);
        // Each rank is a suffix no other rank has, so a free id comes before the ranks run past the ids taken.
        while (taken.Contains(id))
        {
            rank++;
            id = Ranked(baseName, rank);
        }

        taken.Add(id);
        return new WorkflowId(id);
    }

    private static string Ranked(string baseName, int rank)
    {
        var suffix = "-" + rank.ToString(CultureInfo.InvariantCulture);
        return Cut(baseName, LongestId - suffix.Length) + suffix;
    }

    private static string Cut(string baseName, int longest) => baseName[..Math.Min(longest, baseName.Length)].TrimEnd('-');

    [GeneratedRegex("[^a-z0-9_]+")]
    private static partial Regex Outside();

    [GeneratedRegex("^-+|-+\\z")]
    private static partial Regex Outer();
}
