using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names a replay writes and reads (FR-302, Q4 and Q5 of the replayed impact): the verified examples behind the prefix
/// <c>ex-</c>, the traffic samples behind <c>trafic-</c> with their rank and the calls of their class
/// (<c>trafic-1-400-appels</c>), and the replay test the team's CI launches, <c>rejeu-</c> and the version in force.
/// </summary>
public static class ReplayNames
{
    private const string ExamplePrefix = "ex-";
    private const string SamplePrefix = "trafic-";
    private const string TestPrefix = "rejeu-";

    /// <summary>The name a verified example takes in the replay: <c>ex-remboursement-01</c>.</summary>
    public static string OfExample(string name) => ExamplePrefix + name;

    /// <summary>The name of the sample written at that rank, from 1, representing these calls: <c>trafic-1-400-appels</c>.</summary>
    public static string OfSample(int rank, long calls) =>
        string.Create(CultureInfo.InvariantCulture, $"{SamplePrefix}{rank}-{calls}-appels");

    /// <summary>The name of the replay test of a version proposed, after the version in force: <c>rejeu-2.3.0</c>.</summary>
    public static string TestOf(ApiVersion inForce) => TestPrefix + inForce.Value;

    /// <summary>Whether the request of that name is a verified example.</summary>
    internal static bool IsExample(string name) => name.StartsWith(ExamplePrefix, StringComparison.Ordinal);

    /// <summary>Whether the request of that name is a traffic sample.</summary>
    internal static bool IsSample(string name) => name.StartsWith(SamplePrefix, StringComparison.Ordinal);

    /// <summary>The calls a sample of that name represents; none when its name carries no number of calls.</summary>
    internal static long CallsOf(string sample) =>
        sample.Split('-') is [_, _, var calls, ..] && long.TryParse(calls, NumberStyles.None, CultureInfo.InvariantCulture, out var counted) ? counted : 0;
}
