namespace Foundry.Domain.ContractScores;

/// <summary>The criteria the grid counts for an audience, and its bonuses, whose absence costs nothing.</summary>
public sealed record AudienceCriteria(IReadOnlyList<GridCriterion> Counted, IReadOnlyList<Criterion> Bonuses)
{
    /// <summary>The names of them all.</summary>
    internal IEnumerable<CriterionName> Names() => Counted.Select(counted => counted.Criterion).Concat(Bonuses).Select(criterion => criterion.Name);

    /// <summary>The points this contract earns on each criterion it holds something to judge for, then on each bonus it gives.</summary>
    internal IReadOnlyList<CriterionPoints> PointsOf(DeclaredContract contract) =>
    [
        .. Counted.SelectMany(criterion => criterion.PointsOf(contract)),
        .. Bonuses.Where(bonus => IsGiven(bonus.Judge(contract))).Select(bonus => new CriterionPoints(bonus.Name.Code, Points.Bonus)),
    ];

    private static bool IsGiven(Share found) => found.HasSubject() && found.IsWhole();
}
