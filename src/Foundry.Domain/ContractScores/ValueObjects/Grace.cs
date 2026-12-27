namespace Foundry.Domain.ContractScores;

/// <summary>
/// The time a stricter grid leaves a contract before its status falls: the level it had, and until when it keeps it. The points
/// are those of the grid in force at once; only the status waits.
/// </summary>
public sealed record Grace(ReadinessLevel Level, DateTimeOffset Until)
{
    /// <summary>How long a level is kept once the grid changed: the time to correct a contract and to publish it.</summary>
    private static readonly TimeSpan Length = TimeSpan.FromDays(30);

    /// <summary>The grace of a contract the grid took from this readiness to another; none when it did not fall. One already running keeps its end.</summary>
    internal static Grace? From(Readiness before, ReachedLevel reached, DateTimeOffset at) =>
        reached.Level < before.Level ? new Grace(before.Level, before.Grace?.Until ?? at + Length) : null;

    internal bool IsOverAt(DateTimeOffset now) => now >= Until;
}
