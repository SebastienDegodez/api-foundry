using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Grid;

namespace Foundry.Application.ContractScores;

/// <summary>The last score of the contract of an API: the version scored, when, and its points for the agents and for the humans, and, for its
/// owner team alone, how to earn more, what brings the most first, and what is too heavy for an agent; none for anyone else; and why it moved, the most recent first.</summary>
public sealed record ContractScoreViewModel(string Version, DateTimeOffset ScoredAt, AudienceScoreViewModel Agents, AudienceScoreViewModel Humans, IReadOnlyList<ImprovementViewModel>? Improvements, IReadOnlyList<OverloadViewModel>? Overloads, IReadOnlyList<ScoreMoveViewModel> Moves)
{
    internal static ContractScoreViewModel Of(ScoreHistory history, bool detailed) => Of(history.Last, detailed, [.. history.Moves.Select(move => ScoreMoveViewModel.Of(move, detailed))]);

    internal static ContractScoreViewModel Of(KeptScore kept, bool detailed, IReadOnlyList<ScoreMoveViewModel> moves) => new(
        kept.Origin.Text.Api.Version.Value,
        kept.Origin.Scoring.At,
        AudienceScoreViewModel.OfAgents(kept.Appraisal.Score, detailed),
        AudienceScoreViewModel.OfHumans(kept.Appraisal.Score, detailed),
        detailed ? [.. kept.Appraisal.Advice.Improvements.Select(ImprovementViewModel.Of)] : null,
        detailed ? OverloadViewModel.Of(kept.Appraisal) : null,
        moves);
}

/// <summary>
/// What to do on a criterion, named by its code (<c>conforming-examples</c>), to earn points: those it brings for each audience,
/// at how many places something lacks, and the first of them (<c>Claim › policyId</c>), none when it is the contract itself.
/// </summary>
public sealed record ImprovementViewModel(string Criterion, int Agents, int Humans, int Count, IReadOnlyList<string> Places)
{
    internal static ImprovementViewModel Of(Improvement improvement) => new(
        improvement.Lack.Criterion, improvement.Gain.Agents, improvement.Gain.Humans, improvement.Lack.Where.Count, improvement.Lack.Where.First);
}

/// <summary>
/// The score of a contract for one audience: its points, the share they make out of 100, its status (<c>basic</c>) and the
/// reasons that keep it under the one its points give (<c>encrypted-calls</c>), and what each family of criteria adds up to; the points
/// of each criterion for its owner team alone, none for anyone else.
/// </summary>
public sealed record AudienceScoreViewModel(int Earned, int Possible, int Percent, string Status, IReadOnlyList<string> Limits, IReadOnlyList<FamilyPointsViewModel> Families, IReadOnlyList<CriterionPointsViewModel>? Criteria)
{
    /// <summary>What keeps this status since the grid changed; none when the contract reaches it.</summary>
    public GraceViewModel? Grace { get; init; }

    internal static AudienceScoreViewModel OfAgents(ContractScore score, bool detailed) => Of(score.Agents, "agentic-native", detailed);

    internal static AudienceScoreViewModel OfHumans(ContractScore score, bool detailed) => Of(score.Humans, "exemplary", detailed);

    private static AudienceScoreViewModel Of(AudienceScore score, string best, bool detailed)
    {
        var total = score.Total();
        CriterionPointsViewModel[] criteria = [.. score.Criteria.SelectMany(CriterionPointsViewModel.Of)];
        return new(total.Earned, total.Possible, total.Percent(), Name(score.Readiness.Level, best), score.Readiness.Limits,
            FamilyPointsViewModel.Of(criteria), detailed ? criteria : null)
        {
            Grace = score.Readiness.Grace is { } grace ? new GraceViewModel(grace.Until, score.Missing()) : null,
        };
    }

    internal static string Name(ReadinessLevel level, string best) => level switch
    {
        ReadinessLevel.NotReady => "not-ready",
        ReadinessLevel.Basic => "basic",
        ReadinessLevel.AlmostReady => "almost-ready",
        ReadinessLevel.Ready => "ready",
        ReadinessLevel.Best => best,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
    };
}

/// <summary>Until when a status is kept since the grid changed, and the points that lack to keep it after; none when only a limit is in the way.</summary>
public sealed record GraceViewModel(DateTimeOffset Until, int MissingPoints);

/// <summary>What the criteria of a family (<c>understand</c>) add up to, a family with nothing to judge in the contract left out.</summary>
public sealed record FamilyPointsViewModel(string Family, int Earned, int Possible)
{
    internal static IReadOnlyList<FamilyPointsViewModel> Of(IEnumerable<CriterionPointsViewModel> criteria) =>
        [.. criteria.GroupBy(line => line.Family).Select(family => new FamilyPointsViewModel(family.Key, family.Sum(line => line.Earned), family.Sum(line => line.Possible)))];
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
