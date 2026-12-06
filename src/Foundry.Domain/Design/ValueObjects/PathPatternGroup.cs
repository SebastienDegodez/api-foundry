namespace Foundry.Domain.Design;

/// <summary>A decided pattern and the observed paths it holds, in arrival order (E2.8, E2.12).</summary>
public sealed record PathPatternGroup(DecidedPattern Decided, ObservedPaths Paths)
{
    /// <summary>How many calls it holds.</summary>
    public int Calls() => Paths.Count();

    /// <summary>The first distinct paths it holds, at most that many.</summary>
    public IReadOnlyList<string> Observed(int limit) => [.. Paths.Stream().Select(path => path.Value).Distinct().Take(limit)];
}
