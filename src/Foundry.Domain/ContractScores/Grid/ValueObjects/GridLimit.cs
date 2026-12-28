namespace Foundry.Domain.ContractScores.Grid;

/// <summary>A limit the grid sets before the points, and when it applies to a contract.</summary>
public sealed record GridLimit(ReadinessLimit Limit, Func<JudgedContract, bool> Applies)
{
    /// <summary>The limit of every grid: a contract one of whose references leads to nothing is not ready.</summary>
    internal static GridLimit BrokenReference { get; } = new(new("broken-reference", ReadinessLevel.NotReady), contract => contract.HasBrokenReference);
}

/// <summary>What the grid counts for an audience: its criteria, and its limits.</summary>
public sealed record AudienceGrid(IReadOnlyList<GridCriterion> Criteria, IReadOnlyList<GridLimit> Limits)
{
    /// <summary>The score of this contract for the audience, on its scale, by this version of the grid.</summary>
    internal AudienceScore Score(JudgedContract contract, GridRelease release, ReadinessScale scale) => AudienceScore.Of(
        [.. Criteria.Where(criterion => release.Holds(criterion.Criterion.Code)).SelectMany(criterion => criterion.PointsOf(contract))],
        scale,
        Limits.Where(limit => release.Holds(limit.Limit.Reason) && limit.Applies(contract)).Select(limit => limit.Limit));
}
