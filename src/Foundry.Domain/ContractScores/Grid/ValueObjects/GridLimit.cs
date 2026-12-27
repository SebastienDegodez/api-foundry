namespace Foundry.Domain.ContractScores.Grid;

/// <summary>A limit the grid sets before the points, and when it applies to a contract.</summary>
public sealed record GridLimit(ReadinessLimit Limit, Func<JudgedContract, bool> Applies);

/// <summary>What the grid counts for an audience: its criteria, and its limits.</summary>
public sealed record AudienceGrid(AudienceCriteria Criteria, IReadOnlyList<GridLimit> Limits)
{
    /// <summary>The score of this contract for the audience, by this version of the grid.</summary>
    internal AudienceScore Score(JudgedContract contract, GridRelease release) => AudienceScore.Of(
        Criteria.PointsOf(contract, release),
        Limits.Where(limit => release.Holds(limit.Limit.Reason) && limit.Applies(contract)).Select(limit => limit.Limit));

    /// <summary>The points this contract gains for the audience once nothing lacks on this criterion.</summary>
    internal int GainOn(Criterion criterion, AudienceScore score) => score.GainOf(Criteria.LeftOn(criterion, score));
}
