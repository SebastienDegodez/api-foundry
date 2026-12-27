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
        new(score.Total().Earned, score.Total().Possible, detailed ? [.. score.Criteria.SelectMany(CriterionPointsViewModel.Of)] : null);
}

/// <summary>
/// The points of a contract on a criterion, named by its code (<c>described-fields</c>), with the family it belongs to
/// (<c>understand</c>, <c>call</c>, <c>recover</c>, <c>secure</c>, <c>follow</c>).
/// </summary>
public sealed record CriterionPointsViewModel(string Criterion, string Family, int Earned, int Possible)
{
    /// <summary>The points of a criterion; none for one the grid in force does not hold, until the next pass scores the contract again.</summary>
    internal static IEnumerable<CriterionPointsViewModel> Of(CriterionPoints points) =>
        ScoringGrid.FamilyOf(points.Criterion) is { } family ? [new(points.Criterion, Name(family), points.Points.Earned, points.Points.Possible)] : [];

    private static string Name(CriterionFamily family) => family switch
    {
        CriterionFamily.Understand => "understand",
        CriterionFamily.Call => "call",
        CriterionFamily.Recover => "recover",
        CriterionFamily.Secure => "secure",
        CriterionFamily.Follow => "follow",
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, null),
    };
}
