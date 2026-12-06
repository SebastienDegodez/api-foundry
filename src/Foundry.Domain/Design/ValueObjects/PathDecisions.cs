namespace Foundry.Domain.Design;

/// <summary>
/// The decisions a team space took on its path patterns, in the order taken (E2.12). A correction applies to every call
/// that follows.
/// </summary>
public sealed class PathDecisions
{
    private readonly IReadOnlyList<IPathDecision> decisions;

    public PathDecisions(IEnumerable<IPathDecision> decisions)
    {
        this.decisions = [.. decisions];
    }

    /// <summary>
    /// The pattern of a path once the decisions apply to the pattern <c>path.naming v2</c> proposed for it, one after the
    /// other in the order they were taken, each to what the earlier ones gave: a confirmation of that pattern confirms
    /// it, a correction of that pattern whose corrected pattern fits the path replaces it. The latest decision holds, so
    /// a rename reverted stays reverted; one pass over the decisions.
    /// </summary>
    public DecidedPattern Decide(PathPattern proposed, ObservedPath path) =>
        decisions.Aggregate(new DecidedPattern(proposed, PatternStatus.Proposed), (decided, decision) => decision.ApplyTo(decided, path) ?? decided);

    /// <summary>Whether a person kept this path fixed: it then matches only an operation of that exact path (E2.12).</summary>
    public bool KeepsFixed(ObservedPath path) => decisions.Any(decision => decision.KeepsFixed(path));
}
