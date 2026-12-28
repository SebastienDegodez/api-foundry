namespace Foundry.Domain.ContractScores;

/// <summary>
/// The levels an audience tells apart, and the points each asks for. A person reads five; an agent, four: it uses the API alone, with
/// some gaps, only reads it, or needs a person.
/// </summary>
public sealed class ReadinessScale
{
    private static readonly (int Percent, ReadinessLevel Level)[] Thresholds =
    [
        (90, ReadinessLevel.Best),
        (75, ReadinessLevel.Ready),
        (60, ReadinessLevel.AlmostReady),
        (40, ReadinessLevel.Basic),
        (0, ReadinessLevel.NotReady),
    ];

    private readonly (int Percent, ReadinessLevel Level)[] thresholds;

    private ReadinessScale(params ReadinessLevel[] left) => thresholds = [.. Thresholds.Where(threshold => !left.Contains(threshold.Level))];

    /// <summary>The scale of the agents: nothing between reading an API and using it.</summary>
    public static ReadinessScale Agents { get; } = new(ReadinessLevel.AlmostReady);

    /// <summary>The scale of the humans.</summary>
    public static ReadinessScale Humans { get; } = new();

    /// <summary>The best level of the scale these points reach.</summary>
    internal ReadinessLevel LevelOf(Points total) => thresholds.First(threshold => total.Percent() >= threshold.Percent).Level;

    /// <summary>This level when the scale has it, else the one under it.</summary>
    public ReadinessLevel Nearest(ReadinessLevel level) => thresholds.First(threshold => threshold.Level <= level).Level;

    /// <summary>The share of the points, out of 100, a level asks for, whatever the scale.</summary>
    internal static int LeastPercentOf(ReadinessLevel level) => Thresholds.Single(threshold => threshold.Level == level).Percent;
}
