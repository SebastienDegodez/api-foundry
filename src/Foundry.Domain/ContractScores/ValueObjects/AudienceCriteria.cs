namespace Foundry.Domain.ContractScores;

/// <summary>The criteria the grid counts for an audience, and its bonuses, whose absence costs nothing.</summary>
public sealed record AudienceCriteria(IReadOnlyList<GridCriterion> Counted, IReadOnlyList<Criterion> Bonuses)
{
    /// <summary>Them all, those it counts first.</summary>
    internal IEnumerable<Criterion> All() => Counted.Select(counted => counted.Criterion).Concat(Bonuses);

    /// <summary>The bonuses' points when it is one of them, else what is left to earn on the criterion; none on one it does not count.</summary>
    internal int LeftOn(Criterion criterion, AudienceScore score) =>
        Bonuses.Contains(criterion) ? Points.Bonus.Earned : score.LeftOn(criterion.Name.Code);

    /// <summary>The points this contract earns on each criterion it holds something to judge for, then on each bonus it gives.</summary>
    internal IReadOnlyList<CriterionPoints> PointsOf(DeclaredContract contract) =>
    [
        .. Counted.SelectMany(criterion => criterion.PointsOf(contract)),
        .. Bonuses.Where(bonus => IsGiven(bonus.Judge(contract).Share)).Select(bonus => new CriterionPoints(bonus.Name.Code, Points.Bonus)),
    ];

    private static bool IsGiven(Share found) => found.HasSubject() && found.IsWhole();
}
