namespace Foundry.Domain.ContractScores;

/// <summary>The score of a contract for one audience, the agents or the humans: its points on each criterion, in the order of the grid.</summary>
public sealed record AudienceScore(IReadOnlyList<CriterionPoints> Criteria)
{
    /// <summary>The points of every criterion together.</summary>
    public Points Total() => Criteria.Aggregate(Points.None, (total, criterion) => total.Plus(criterion.Points));
}
