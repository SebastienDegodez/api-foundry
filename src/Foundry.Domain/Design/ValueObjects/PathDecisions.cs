namespace Foundry.Domain.Design;

/// <summary>
/// The decisions a team space took on its path patterns, in the order taken (E2.12). A correction applies to every call
/// that follows.
/// </summary>
public sealed class PathDecisions
{
    /// <summary>The path decisions a team space keeps at most (E2.12).</summary>
    public const int Limit = 10_000;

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

    /// <summary>
    /// The decision to keep in the journal, with its decider and time; refused with <see cref="PathDecisionsFullException"/>
    /// when the team space already keeps <see cref="Limit"/> decisions (E2.12).
    /// </summary>
    public static PathPatternDecided Kept(int alreadyKept, IPathDecision decision, PathDecisionStamp stamp) =>
        alreadyKept >= Limit ? throw new PathDecisionsFullException(Limit) : new PathPatternDecided(decision, stamp);

    /// <summary>The confirmation of a proposed pattern; none when the pattern is already decided (E2.12).</summary>
    public static PathConfirmation? Confirmation(PathPattern pattern, PatternStatus status) =>
        status == PatternStatus.Proposed ? new PathConfirmation(pattern) : null;

    /// <summary>The correction of a proposed pattern; none when it corrects the pattern into itself (E2.12).</summary>
    public static PathCorrection? Correction(PathPattern proposed, PathPattern corrected)
    {
        var correction = new PathCorrection(proposed, corrected);
        return correction.Corrected.Text() == proposed.Text() ? null : correction;
    }
}
