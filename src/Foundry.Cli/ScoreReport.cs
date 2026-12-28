using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.ContractScores;

namespace Foundry.Cli;

/// <summary>
/// The points of <c>foundry score --json</c> (#1007): the published schema <c>schemas/contract-score.v1.json</c>, whose names are
/// those the agent and the page of an API read. No key is removed nor renamed without another <see cref="SchemaVersion"/>.
/// </summary>
internal sealed record ScoreReport(AudienceScoreViewModel Agents, AudienceScoreViewModel Humans, IReadOnlyList<ImprovementViewModel> Improvements, IReadOnlyList<OverloadViewModel> Overloads)
{
    [JsonPropertyOrder(-1)]
    public int SchemaVersion { get; } = 1;

    public static ScoreReport Of(ContractAppraisalViewModel score) => new(score.Agents, score.Humans, score.Improvements, score.Overloads);

    /// <summary>The document, on one line of ASCII, as the one of <see cref="CallReport"/>.</summary>
    public string Document() => JsonSerializer.Serialize(this, ScoreReportJson.Default.ScoreReport) + "\n";
}

/// <summary>The JSON of the points, generated at build time (Native AOT, no reflection): camel-case names, null written.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ScoreReport))]
internal sealed partial class ScoreReportJson : JsonSerializerContext;
