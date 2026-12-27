namespace Foundry.Domain.ContractScores;

/// <summary>The score of a contract for one audience, the agents or the humans: its points on each criterion, in the order of the grid, and its status.</summary>
public sealed record AudienceScore(IReadOnlyList<CriterionPoints> Criteria, Readiness Readiness)
{
    /// <summary>The points of every criterion together, the bonuses included, up to those a contract could earn.</summary>
    public Points Total() => TotalOf(Criteria);

    /// <summary>The score these points give, under the limits of the contract.</summary>
    internal static AudienceScore Of(IReadOnlyList<CriterionPoints> criteria, IEnumerable<ReadinessLimit> limits) =>
        new(criteria, Readiness.Of(TotalOf(criteria), limits));

    /// <summary>The points on this criterion; none on one it does not hold.</summary>
    internal Points On(string criterion) => Criteria.FirstOrDefault(points => points.Criterion == criterion)?.Points ?? Points.None;

    /// <summary>The points left to earn on this criterion; none on one it does not hold.</summary>
    internal int LeftOn(string criterion) =>
        On(criterion).Possible - On(criterion).Earned;

    /// <summary>Whether the status waits for this criterion, whatever the points.</summary>
    internal bool WaitsFor(string criterion) => Readiness.Limits.Contains(criterion);

    /// <summary>What these points would add to the total, which stays under those a contract could earn.</summary>
    internal int GainOf(int points) => SumOf(Criteria).Plus(new Points(points, 0)).Capped().Earned - Total().Earned;

    private static Points TotalOf(IEnumerable<CriterionPoints> criteria) => SumOf(criteria).Capped();

    private static Points SumOf(IEnumerable<CriterionPoints> criteria) =>
        criteria.Aggregate(Points.None, (total, criterion) => total.Plus(criterion.Points));
}
