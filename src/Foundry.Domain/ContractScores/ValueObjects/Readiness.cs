namespace Foundry.Domain.ContractScores;

/// <summary>How ready a contract is for an audience, the least ready first. Each audience names its own on its <see cref="ReadinessScale"/>.</summary>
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

/// <summary>The level a contract reaches by the grid: the one its points give, unless a limit it meets keeps it lower.</summary>
public sealed record ReachedLevel(ReadinessLevel Given, IReadOnlyList<ReadinessLimit> Met)
{
    public ReadinessLevel Level => Met.Select(limit => limit.Highest).Append(Given).Min();
}

/// <summary>The status of a contract for an audience: the level it reaches, or the one it keeps for a while since the grid changed.</summary>
public sealed record Readiness(ReachedLevel Reached, Grace? Grace)
{
    /// <summary>The level shown: the one kept, while there is one.</summary>
    public ReadinessLevel Level => Grace?.Level ?? Reached.Level;

    /// <summary>The reasons that keep the contract under the level its points give, or that would take the one it keeps for a while.</summary>
    public IReadOnlyList<string> Limits =>
        [.. Reached.Met.Where(limit => limit.Highest < Reached.Given || limit.Highest < Level).Select(limit => limit.Reason)];

    /// <summary>The points this total lacks for the level shown: none once it has them, when only a limit is in the way.</summary>
    internal int MissingFrom(Points total) => total.MissingFor(ReadinessScale.LeastPercentOf(Level));

    /// <summary>The status these points give on the scale of the audience, under the limits of the contract.</summary>
    internal static Readiness Of(Points total, ReadinessScale scale, IEnumerable<ReadinessLimit> limits) =>
        new(new ReachedLevel(scale.LevelOf(total), [.. limits]), null);

    /// <summary>This readiness, kept with the levels of another scale, on this one: a level it does not have is the one under it, and a grace that keeps nothing more is over.</summary>
    public Readiness On(ReadinessScale scale)
    {
        var reached = Reached with { Given = scale.Nearest(Reached.Given) };
        return new(reached, Grace is not null && scale.Nearest(Grace.Level) > reached.Level ? Grace with { Level = scale.Nearest(Grace.Level) } : null);
    }
}
