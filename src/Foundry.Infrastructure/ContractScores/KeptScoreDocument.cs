using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// The JSON document of the last score of an API, the same in a file and in a row of a database: the API and the version scored,
/// the print of its contract, the version of the grid, the date in ISO-8601, UTC, and, for each audience, its status and its points on each criterion, then what to
/// improve; of the contract, only the names of the first places to improve, never a description nor an example.
/// </summary>
internal sealed record KeptScoreDocument(string Api, string Version, string Print, int Grid, string ScoredAt, StoredAudience Agents, StoredAudience Humans, List<StoredImprovement> Improvements)
{
    internal static string TextOf(KeptScore kept) => JsonSerializer.Serialize(Of(kept), KeptScoreJson.Default.KeptScoreDocument);

    /// <summary>The score a document holds; none, told to <paramref name="skipped"/>, when it cannot be read: the next pass writes it again.</summary>
    internal static KeptScore? Read(string document, Action<string> skipped) => StoredRows.ReadOrSkip(
        document, text => JsonSerializer.Deserialize(text, KeptScoreJson.Default.KeptScoreDocument)?.Score(), skipped, "Ignored the unreadable score of a contract: ");

    private static KeptScoreDocument Of(KeptScore kept)
    {
        var (text, scoring) = (kept.Origin.Text, kept.Origin.Scoring);
        return new(text.Api.Name.Value, text.Api.Version.Value, text.Print, scoring.GridVersion, StoreFiles.InstantText(scoring.At),
            StoredAudience.Of(kept.Appraisal.Score.Agents), StoredAudience.Of(kept.Appraisal.Score.Humans), [.. kept.Appraisal.Improvements.Select(StoredImprovement.Of)]);
    }

    private KeptScore Score() => new(
        new ScoreOrigin(new ScoredText(ApiIdentity.Of(Api, Version), Print), new Scoring(Grid, StoreFiles.Instant(ScoredAt))),
        new ContractAppraisal(new ContractScore(Agents.Score(), Humans.Score()), [.. Improvements.Select(improvement => improvement.Improvement())]));
}

/// <summary>The score for an audience: its level, the reasons of its limits, and its points on each criterion.</summary>
internal sealed record StoredAudience(ReadinessLevel Level, List<string> Limits, List<StoredCriterion> Criteria)
{
    internal static StoredAudience Of(AudienceScore score) => new(
        score.Readiness.Level,
        [.. score.Readiness.Limits],
        [.. score.Criteria.Select(points => new StoredCriterion(points.Criterion, points.Points.Earned, points.Points.Possible))]);

    internal AudienceScore Score() => new(
        [.. Criteria.Select(criterion => new CriterionPoints(criterion.Criterion, new Points(criterion.Earned, criterion.Possible)))],
        new Readiness(Level, Limits));
}

/// <summary>The points of a criterion, named by its code.</summary>
internal sealed record StoredCriterion(string Criterion, int Earned, int Possible);

/// <summary>What to improve on a criterion: the points it brings, at how many places, and the first of them.</summary>
internal sealed record StoredImprovement(string Criterion, int Agents, int Humans, int Count, List<string> Places)
{
    internal static StoredImprovement Of(Improvement improvement) => new(
        improvement.Lack.Criterion, improvement.Gain.Agents, improvement.Gain.Humans, improvement.Lack.Where.Count, [.. improvement.Lack.Where.First]);

    internal Improvement Improvement() => new(new Lack(Criterion, new LackingPlaces(Count, Places)), new PointsToGain(Agents, Humans));
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(KeptScoreDocument))]
internal sealed partial class KeptScoreJson : JsonSerializerContext;
