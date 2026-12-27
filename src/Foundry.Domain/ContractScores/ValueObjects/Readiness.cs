namespace Foundry.Domain.ContractScores;

/// <summary>How ready a contract is for an audience, the least ready first. The best one is « Agentic native » for the agents, « Exemplary » for the humans.</summary>
public enum ReadinessLevel
{
    NotReady,
    Basic,
    AlmostReady,
    Ready,
    Best,
}

/// <summary>What keeps a contract from a better level whatever its points: its reason, a code (<c>broken-reference</c>), and the best level it allows.</summary>
public sealed record ReadinessLimit(string Reason, ReadinessLevel Highest);

/// <summary>The level a contract reaches by the grid: that of its points, and the reasons of the limits that keep it lower.</summary>
public sealed record ReachedLevel(ReadinessLevel Level, IReadOnlyList<string> Limits);

/// <summary>The status of a contract for an audience: the level it reaches, or the one it keeps for a while since the grid changed.</summary>
public sealed record Readiness(ReachedLevel Reached, Grace? Grace)
{
    private static readonly (int Percent, ReadinessLevel Level)[] Thresholds =
    [
        (90, ReadinessLevel.Best),
        (75, ReadinessLevel.Ready),
        (60, ReadinessLevel.AlmostReady),
        (40, ReadinessLevel.Basic),
        (0, ReadinessLevel.NotReady),
    ];

    /// <summary>A status without grace.</summary>
    public Readiness(ReadinessLevel level, IReadOnlyList<string> limits)
        : this(new ReachedLevel(level, limits), null)
    {
    }

    /// <summary>The level shown: the one kept, while there is one.</summary>
    public ReadinessLevel Level => Grace?.Level ?? Reached.Level;

    /// <summary>The reasons that keep the contract under the level its points give.</summary>
    public IReadOnlyList<string> Limits => Reached.Limits;

    /// <summary>The points this total lacks for the level shown: none once it has them, when only a limit is in the way.</summary>
    internal int MissingFrom(Points total) => total.MissingFor(Thresholds.Single(threshold => threshold.Level == Level).Percent);

    /// <summary>The status these points give, under the limits of the contract.</summary>
    internal static Readiness Of(Points total, IEnumerable<ReadinessLimit> limits)
    {
        var earned = Thresholds.First(threshold => total.Percent() >= threshold.Percent).Level;
        var binding = limits.Where(limit => limit.Highest < earned).ToList();
        return new Readiness(binding.Select(limit => limit.Highest).Append(earned).Min(), [.. binding.Select(limit => limit.Reason)]);
    }
}
