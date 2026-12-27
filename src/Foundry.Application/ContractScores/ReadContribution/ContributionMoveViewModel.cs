using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;

namespace Foundry.Application.ContractScores;

/// <summary>
/// A rise or a fall of what Foundry and Microcks add to an API: when a pass counted it, the total before and after, and the needs
/// whose points changed for its owner team alone, none for anyone else.
/// </summary>
public sealed record ContributionMoveViewModel(DateTimeOffset At, PointsViewModel From, PointsViewModel To, IReadOnlyList<NeedMoveViewModel>? Needs)
{
    internal static ContributionMoveViewModel Of(ContributionMove move, bool detailed) => new(
        move.At,
        PointsViewModel.Of(move.Change.Total.From),
        PointsViewModel.Of(move.Change.Total.To),
        detailed ? [.. move.Change.Needs.Select(NeedMoveViewModel.Of)] : null);
}

/// <summary>The points of a need before and after, none possible on the side where the API had nothing to judge.</summary>
public sealed record NeedMoveViewModel(string Need, PointsViewModel From, PointsViewModel To)
{
    internal static NeedMoveViewModel Of(NeedMove move) => new(move.Need, PointsViewModel.Of(move.Points.From), PointsViewModel.Of(move.Points.To));
}
