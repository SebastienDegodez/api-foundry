namespace Foundry.Domain.ContractScores.Contributions;

/// <summary>A rise or a fall of what Foundry and Microcks add to an API: when a pass counted it, and what changed.</summary>
public sealed record ContributionMove(DateTimeOffset At, ContributionChange Change);

/// <summary>The total before and after, and the needs whose points changed, in the order of the grid, those that left the total last.</summary>
public sealed record ContributionChange(PointsChange Total, IReadOnlyList<NeedMove> Needs)
{
    internal static ContributionChange Between(Contribution before, Contribution after) => new(
        new PointsChange(before.Total(), after.Total()),
        [
            .. after.Needs.Concat(before.Needs).Select(points => points.Need).Distinct(StringComparer.Ordinal)
                .Select(need => new NeedMove(need, new PointsChange(before.On(need), after.On(need))))
                .Where(move => move.Points.From != move.Points.To),
        ]);

    internal bool IsNothing() => Needs.Count == 0;
}

/// <summary>A need, named by its code, whose points changed; none possible on the side where the API had nothing to judge.</summary>
public sealed record NeedMove(string Need, PointsChange Points);
