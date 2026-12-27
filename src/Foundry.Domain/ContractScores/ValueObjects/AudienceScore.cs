namespace Foundry.Domain.ContractScores;

/// <summary>The score of a contract for one audience, the agents or the humans: its points on each criterion, in the order of the grid, and its status.</summary>
public sealed record AudienceScore(IReadOnlyList<CriterionPoints> Criteria, Readiness Readiness)
{
    /// <summary>The points of every criterion together, the bonuses included, up to those a contract could earn.</summary>
    public Points Total() => TotalOf(Criteria);

    /// <summary>The score these points give, under the limits of the contract.</summary>
    internal static AudienceScore Of(IReadOnlyList<CriterionPoints> criteria, IEnumerable<ReadinessLimit> limits) =>
        new(criteria, Readiness.Of(TotalOf(criteria), limits));

    private static Points TotalOf(IEnumerable<CriterionPoints> criteria) =>
        criteria.Aggregate(Points.None, (total, criterion) => total.Plus(criterion.Points)).Capped();
}
