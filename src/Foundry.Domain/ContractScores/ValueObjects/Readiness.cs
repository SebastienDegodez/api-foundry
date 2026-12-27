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

/// <summary>The status of a contract for an audience: its level, and the reasons of the limits that keep it under the level its points give.</summary>
public sealed record Readiness(ReadinessLevel Level, IReadOnlyList<string> Limits)
{
    private static readonly (int Percent, ReadinessLevel Level)[] Thresholds =
    [
        (90, ReadinessLevel.Best),
        (75, ReadinessLevel.Ready),
        (60, ReadinessLevel.AlmostReady),
        (40, ReadinessLevel.Basic),
        (0, ReadinessLevel.NotReady),
    ];

    /// <summary>The status these points give, under the limits of the contract.</summary>
    internal static Readiness Of(Points total, IEnumerable<ReadinessLimit> limits)
    {
        var earned = Thresholds.First(threshold => total.Percent() >= threshold.Percent).Level;
        var binding = limits.Where(limit => limit.Highest < earned).ToList();
        return new Readiness(binding.Select(limit => limit.Highest).Append(earned).Min(), [.. binding.Select(limit => limit.Reason)]);
    }
}
