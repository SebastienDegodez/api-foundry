using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>The last score of the contract of an API: the version scored, when, and its points for the agents and for the humans.</summary>
public sealed record ContractScoreViewModel(string Version, DateTimeOffset ScoredAt, AudienceScoreViewModel Agents, AudienceScoreViewModel Humans)
{
    internal static ContractScoreViewModel Of(KeptScore kept, bool detailed) => new(
        kept.Origin.Text.Api.Version.Value,
        kept.Origin.Scoring.At,
        AudienceScoreViewModel.Of(kept.Score.Agents, "agentic-native", detailed),
        AudienceScoreViewModel.Of(kept.Score.Humans, "exemplary", detailed));
}

/// <summary>
/// The score of a contract for one audience: its points, the share they make out of 100, its status (<c>basic</c>) and the
/// reasons that keep it under the one its points give (<c>clear-http</c>); the points of each criterion for its owner team
/// alone, none for anyone else.
/// </summary>
public sealed record AudienceScoreViewModel(int Earned, int Possible, int Percent, string Status, IReadOnlyList<string> Limits, IReadOnlyList<CriterionPointsViewModel>? Criteria)
{
    internal static AudienceScoreViewModel Of(AudienceScore score, string best, bool detailed)
    {
        var total = score.Total();
        return new(total.Earned, total.Possible, total.Percent(), Name(score.Readiness.Level, best), score.Readiness.Limits,
            detailed ? [.. score.Criteria.SelectMany(CriterionPointsViewModel.Of)] : null);
    }

    private static string Name(ReadinessLevel level, string best) => level switch
    {
        ReadinessLevel.NotReady => "not-ready",
        ReadinessLevel.Basic => "basic",
        ReadinessLevel.AlmostReady => "almost-ready",
        ReadinessLevel.Ready => "ready",
        ReadinessLevel.Best => best,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
    };
}

/// <summary>
/// The points of a contract on a criterion, named by its code (<c>described-fields</c>), with the family it belongs to
/// (<c>understand</c>, <c>call</c>, <c>recover</c>, <c>secure</c>, <c>follow</c>, <c>bonus</c>); a bonus has points earned and none possible.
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
        CriterionFamily.Bonus => "bonus",
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, null),
    };
}
