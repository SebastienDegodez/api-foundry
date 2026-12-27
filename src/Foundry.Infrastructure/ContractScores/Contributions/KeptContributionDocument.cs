using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores.Contributions;

/// <summary>
/// The JSON document of what Foundry and Microcks add to an API, the same in a file and in a row of a database: the API, its points on
/// each need, by code, and its moves, each with its date in ISO-8601, UTC. Never an example nor a call.
/// </summary>
internal sealed record KeptContributionDocument(string Api, List<StoredNeed> Needs, List<StoredContributionMove> Moves)
{
    internal static string TextOf(ApiName api, ContributionHistory history) => JsonSerializer.Serialize(
        new KeptContributionDocument(
            api.Value,
            [.. history.Last.Needs.Select(points => new StoredNeed(points.Need, StoredPoints.Of(points.Points)))],
            [.. history.Moves.Select(StoredContributionMove.Of)]),
        KeptContributionJson.Default.KeptContributionDocument);

    /// <summary>What a document holds; none, told to <paramref name="skipped"/>, when it cannot be read: the next pass writes it again.</summary>
    internal static KeptContribution? Read(string document, Action<string> skipped) => StoredRows.ReadOrSkip(
        document, text => JsonSerializer.Deserialize(text, KeptContributionJson.Default.KeptContributionDocument) is { } kept ? new KeptContribution(new ApiName(kept.Api), kept.History()) : null, skipped, "Ignored the unreadable contribution to an API: ");

    private ContributionHistory History() =>
        new(new Contribution([.. Needs.Select(need => new NeedPoints(need.Need, need.Points.Points()))]), [.. Moves.Select(move => move.Move())]);
}

/// <summary>What a document holds: the API, and its history.</summary>
internal sealed record KeptContribution(ApiName Api, ContributionHistory History);

/// <summary>The points of a need, named by its code.</summary>
internal sealed record StoredNeed(string Need, StoredPoints Points);

/// <summary>Points earned out of those possible.</summary>
internal sealed record StoredPoints(int Earned, int Possible)
{
    internal static StoredPoints Of(Points points) => new(points.Earned, points.Possible);

    internal Points Points() => new(Earned, Possible);
}

/// <summary>A move: its date, the total before and after, and the needs whose points changed.</summary>
internal sealed record StoredContributionMove(string At, StoredPoints From, StoredPoints To, List<StoredNeedMove> Needs)
{
    internal static StoredContributionMove Of(ContributionMove move) => new(
        StoreFiles.InstantText(move.At), StoredPoints.Of(move.Change.Total.From), StoredPoints.Of(move.Change.Total.To),
        [.. move.Change.Needs.Select(need => new StoredNeedMove(need.Need, StoredPoints.Of(need.Points.From), StoredPoints.Of(need.Points.To)))]);

    internal ContributionMove Move() => new(StoreFiles.Instant(At), new ContributionChange(
        new PointsChange(From.Points(), To.Points()),
        [.. Needs.Select(need => new NeedMove(need.Need, new PointsChange(need.From.Points(), need.To.Points())))]));
}

/// <summary>The points of a need, before and after.</summary>
internal sealed record StoredNeedMove(string Need, StoredPoints From, StoredPoints To);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(KeptContributionDocument))]
internal sealed partial class KeptContributionJson : JsonSerializerContext;
