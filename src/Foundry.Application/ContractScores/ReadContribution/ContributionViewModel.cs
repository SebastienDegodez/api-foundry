using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;

namespace Foundry.Application.ContractScores;

/// <summary>What Foundry and Microcks add to an API: the total, the points of each need for its owner team alone, none for anyone else, and how it moved.</summary>
public sealed record ContributionViewModel(int Earned, int Possible, IReadOnlyList<NeedPointsViewModel>? Needs, IReadOnlyList<ContributionMoveViewModel> Moves)
{
    /// <summary>When the traffic of the API was last compared with its contract, which may be before the traffic Foundry still holds; none when it never was.</summary>
    public DateTimeOffset? TrafficComparedAt { get; init; }

    internal static ContributionViewModel Of(Contribution contribution, IReadOnlyList<ContributionMove> moves, bool detailed) => new(
        contribution.Total().Earned,
        contribution.Total().Possible,
        detailed ? [.. contribution.Needs.Select(NeedPointsViewModel.Of)] : null,
        [.. moves.Select(move => ContributionMoveViewModel.Of(move, detailed))]);
}

/// <summary>The points of an API on a need, named by its code (<c>reviewed-examples</c>).</summary>
public sealed record NeedPointsViewModel(string Need, int Earned, int Possible)
{
    internal static NeedPointsViewModel Of(NeedPoints points) => new(points.Need, points.Points.Earned, points.Points.Possible);
}
