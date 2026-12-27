namespace Foundry.Domain.ContractScores;

/// <summary>What Foundry and Microcks add to an API: its points on each need, in the order of the grid, never part of the score of its contract.</summary>
public sealed record Contribution(IReadOnlyList<NeedPoints> Needs)
{
    /// <summary>The points of every need together.</summary>
    public Points Total() => Needs.Aggregate(Points.None, (total, need) => total.Plus(need.Points));
}

/// <summary>The points of an API on a need, named by its code (<c>mock</c>).</summary>
public sealed record NeedPoints(string Need, Points Points);
