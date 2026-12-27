using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// The JSON document of the last score of an API, the same in a file and in a row of a database: the API and the version scored,
/// the print of its contract, the version of the grid, the date in ISO-8601, UTC, and the points of each criterion; never a text of the contract.
/// </summary>
internal sealed record KeptScoreDocument(string Api, string Version, string Print, int Grid, string ScoredAt, List<StoredCriterion> Agents, List<StoredCriterion> Humans)
{
    internal static string TextOf(KeptScore kept) => JsonSerializer.Serialize(Of(kept), KeptScoreJson.Default.KeptScoreDocument);

    /// <summary>The score a document holds; none, told to <paramref name="skipped"/>, when it cannot be read: the next pass writes it again.</summary>
    internal static KeptScore? Read(string document, Action<string> skipped) => StoredRows.ReadOrSkip(
        document, text => JsonSerializer.Deserialize(text, KeptScoreJson.Default.KeptScoreDocument)?.Score(), skipped, "Ignored the unreadable score of a contract: ");

    private static KeptScoreDocument Of(KeptScore kept)
    {
        var (text, scoring) = (kept.Origin.Text, kept.Origin.Scoring);
        return new(text.Api.Name.Value, text.Api.Version.Value, text.Print, scoring.GridVersion, StoreFiles.InstantText(scoring.At),
            StoredCriterion.AllOf(kept.Score.Agents), StoredCriterion.AllOf(kept.Score.Humans));
    }

    private KeptScore Score() => new(
        new ScoreOrigin(new ScoredText(ApiIdentity.Of(Api, Version), Print), new Scoring(Grid, StoreFiles.Instant(ScoredAt))),
        new ContractScore(StoredCriterion.Audience(Agents), StoredCriterion.Audience(Humans)));
}

/// <summary>The points of a criterion, named by its code.</summary>
internal sealed record StoredCriterion(string Criterion, int Earned, int Possible)
{
    internal static List<StoredCriterion> AllOf(AudienceScore score) =>
        [.. score.Criteria.Select(points => new StoredCriterion(points.Criterion, points.Points.Earned, points.Points.Possible))];

    internal static AudienceScore Audience(List<StoredCriterion> stored) =>
        new([.. stored.Select(criterion => new CriterionPoints(criterion.Criterion, new Points(criterion.Earned, criterion.Possible)))]);
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(KeptScoreDocument))]
internal sealed partial class KeptScoreJson : JsonSerializerContext;
