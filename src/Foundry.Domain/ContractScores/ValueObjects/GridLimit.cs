namespace Foundry.Domain.ContractScores;

/// <summary>A limit the grid sets before the points, and when it applies to a contract.</summary>
public sealed record GridLimit(ReadinessLimit Limit, Func<ContractToScore, bool> Applies);

/// <summary>What the grid counts for an audience: its criteria, and its limits.</summary>
public sealed record AudienceGrid(IReadOnlyList<GridCriterion> Criteria, IReadOnlyList<GridLimit> Limits)
{
    /// <summary>The score of this contract for the audience.</summary>
    internal AudienceScore Score(ContractToScore contract) => AudienceScore.Of(
        [.. Criteria.SelectMany(criterion => criterion.PointsOf(contract.Declared))],
        Limits.Where(limit => limit.Applies(contract)).Select(limit => limit.Limit));
}
