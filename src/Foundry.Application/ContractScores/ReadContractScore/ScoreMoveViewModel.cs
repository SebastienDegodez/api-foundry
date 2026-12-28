using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Grid;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Why the score of an API moved: when, the version of its contract scored then, the cause (<c>contract</c>, <c>grid</c> or <c>agent-card</c>), and
/// what moved for each audience.
/// </summary>
public sealed record ScoreMoveViewModel(DateTimeOffset At, string Version, string Cause, AudienceMoveViewModel Agents, AudienceMoveViewModel Humans)
{
    internal static ScoreMoveViewModel Of(ScoreMove move, bool detailed) => new(
        move.Trace.Origin.Scoring.At,
        move.Trace.Origin.Text.Api.Version.Value,
        move.Trace.Cause switch
        {
            MoveCause.Contract => "contract",
            MoveCause.Grid => "grid",
            MoveCause.AgentCard => "agent-card",
            _ => throw new ArgumentOutOfRangeException(nameof(move), move.Trace.Cause, null),
        },
        AudienceMoveViewModel.Of(move.Moved.Agents, StatusNames.OfAgents, detailed),
        AudienceMoveViewModel.Of(move.Moved.Humans, StatusNames.OfHumans, detailed));
}

/// <summary>What moved for one audience: its total and its status, before and after; the criteria whose points changed for its owner team alone, none for anyone else.</summary>
public sealed record AudienceMoveViewModel(StandingViewModel From, StandingViewModel To, IReadOnlyList<CriterionMoveViewModel>? Criteria)
{
    internal static AudienceMoveViewModel Of(AudienceMove move, Func<ReadinessLevel, string> named, bool detailed) => new(
        StandingViewModel.Of(move.Overall.From, named),
        StandingViewModel.Of(move.Overall.To, named),
        detailed ? [.. move.Criteria.Select(CriterionMoveViewModel.Of)] : null);
}

/// <summary>A total, its share out of 100 and the status it had (<c>basic</c>).</summary>
public sealed record StandingViewModel(int Earned, int Possible, int Percent, string Status)
{
    internal static StandingViewModel Of(Standing standing, Func<ReadinessLevel, string> named) =>
        new(standing.Total.Earned, standing.Total.Possible, standing.Total.Percent(), named(standing.Level));
}

/// <summary>The points of a criterion before and after, none possible on the side where the contract had nothing to judge.</summary>
public sealed record CriterionMoveViewModel(string Criterion, PointsViewModel From, PointsViewModel To)
{
    internal static CriterionMoveViewModel Of(CriterionMove move) => new(move.Criterion, PointsViewModel.Of(move.Points.From), PointsViewModel.Of(move.Points.To));
}

/// <summary>Points earned out of those possible.</summary>
public sealed record PointsViewModel(int Earned, int Possible)
{
    internal static PointsViewModel Of(Points points) => new(points.Earned, points.Possible);
}
