using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>What Foundry and Microcks add to an API: the total, and the points of each need for its owner team alone, none for anyone else.</summary>
public sealed record ContributionViewModel(int Earned, int Possible, IReadOnlyList<NeedPointsViewModel>? Needs)
{
    /// <summary>When the traffic of the API was last compared with its contract, which may be before the traffic Foundry still holds; none when it never was.</summary>
    public DateTimeOffset? TrafficComparedAt { get; init; }

    internal static ContributionViewModel Of(Contribution contribution, bool detailed) =>
        new(contribution.Total().Earned, contribution.Total().Possible, detailed ? [.. contribution.Needs.Select(NeedPointsViewModel.Of)] : null);
}

/// <summary>The points of an API on a need, named by its code (<c>reviewed-examples</c>).</summary>
public sealed record NeedPointsViewModel(string Need, int Earned, int Possible)
{
    internal static NeedPointsViewModel Of(NeedPoints points) => new(points.Need, points.Points.Earned, points.Points.Possible);
}
