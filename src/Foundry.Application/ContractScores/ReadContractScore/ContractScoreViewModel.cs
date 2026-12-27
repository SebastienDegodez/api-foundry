using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>The last score of the contract of an API: the version scored, when, and its points for the agents and for the humans.</summary>
public sealed record ContractScoreViewModel(string Version, DateTimeOffset ScoredAt, AudienceScoreViewModel Agents, AudienceScoreViewModel Humans)
{
    internal static ContractScoreViewModel Of(KeptScore kept, bool detailed) => new(
        kept.Origin.Text.Api.Version.Value,
        kept.Origin.Scoring.At,
        AudienceScoreViewModel.Of(kept.Score.Agents, detailed),
        AudienceScoreViewModel.Of(kept.Score.Humans, detailed));
}

/// <summary>The points of a contract for one audience: the total, and those of each criterion for its owner team alone, none for anyone else.</summary>
public sealed record AudienceScoreViewModel(int Earned, int Possible, IReadOnlyList<CriterionPointsViewModel>? Criteria)
{
    internal static AudienceScoreViewModel Of(AudienceScore score, bool detailed) =>
        new(score.Total().Earned, score.Total().Possible, detailed ? [.. score.Criteria.Select(CriterionPointsViewModel.Of)] : null);
}

/// <summary>The points of a contract on a criterion, named by its code (<c>described-fields</c>).</summary>
public sealed record CriterionPointsViewModel(string Criterion, int Earned, int Possible)
{
    internal static CriterionPointsViewModel Of(CriterionPoints points) => new(points.Criterion, points.Points.Earned, points.Points.Possible);
}
