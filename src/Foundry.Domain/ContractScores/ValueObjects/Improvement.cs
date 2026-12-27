using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;

namespace Foundry.Domain.ContractScores;

/// <summary>What to do to earn points: what is lacking, and the points it brings once done, the rest of the contract unchanged.</summary>
public sealed record Improvement(Lack Lack, PointsToGain Gain);

/// <summary>What a contract lacks on a criterion, named by its code.</summary>
public sealed record Lack(string Criterion, LackingPlaces Where);

/// <summary>Where something is lacking: at how many places, and the first of them, each once; none when it is the contract itself.</summary>
public sealed record LackingPlaces(int Count, IReadOnlyList<string> First)
{
    /// <summary>How many places are kept: what is corrected in one go, the count tells the rest and the next score gives them.</summary>
    private const int Kept = 50;

    internal static LackingPlaces Of(IReadOnlyList<ContractPlace> places) =>
        new(Math.Max(places.Count, 1), [.. places.Distinct().Take(Kept).Select(place => place.Written())]);
}

/// <summary>The points to gain for each audience.</summary>
public sealed record PointsToGain(int Agents, int Humans)
{
    internal int Total() => Agents + Humans;
}
