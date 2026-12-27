namespace Foundry.Domain.ContractScores;

/// <summary>The score of a contract for one audience, the agents or the humans: its points on each criterion, in the order of the grid, and its status.</summary>
public sealed record AudienceScore(IReadOnlyList<CriterionPoints> Criteria, Readiness Readiness)
{
    /// <summary>The points of every criterion together, the bonuses included, up to those a contract could earn.</summary>
    public Points Total() => TotalOf(Criteria);

    /// <summary>The points that lack for the status shown, while it is only kept for a while.</summary>
    public int Missing() => Readiness.MissingFrom(Total());

    /// <summary>This score, by the grid of the one before it, once the contract changed: a grace still runs unless the contract itself lost something.</summary>
    internal AudienceScore After(AudienceScore before) => this with
    {
        Readiness = Readiness with { Grace = LostSince(before) || Readiness.Reached.Level >= before.Readiness.Level ? null : before.Readiness.Grace },
    };

    /// <summary>This score of the same contract by another grid: the level it had is kept for a while.</summary>
    internal AudienceScore ByAnotherGrid(AudienceScore before, DateTimeOffset at) =>
        this with { Readiness = Readiness with { Grace = Grace.From(before.Readiness, Readiness.Reached, at) } };

    /// <summary>This score at this date: without the grace that is over.</summary>
    internal AudienceScore At(DateTimeOffset now) =>
        Readiness.Grace?.IsOverAt(now) is true ? this with { Readiness = Readiness with { Grace = null } } : this;

    private bool LostSince(AudienceScore before) => Total().AreUnder(before.Total()) || Readiness.Reached.Level < before.Readiness.Reached.Level;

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
