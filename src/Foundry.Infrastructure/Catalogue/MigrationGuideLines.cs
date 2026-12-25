using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The review of a migration guide as one JSON line (FR-304), the same in the file and in the database of the state: the
/// API, the guide, the owner team and the date of the review, and, once accepted, the guide published (its explanation and
/// its calls). A line that cannot be read is skipped and reported.
/// </summary>
internal static class MigrationGuideLines
{
    /// <summary>The line of this review of a guide of this API.</summary>
    internal static string LineOf(ApiName api, MigrationGuideReview review)
    {
        var (reviewer, published) = review.Verdict;
        var calls = published?.Calls;
        return JsonSerializer.Serialize(new MigrationGuideLine(
            api.Value, review.Guide.Text, reviewer.Team.Value, StoreFiles.InstantText(reviewer.At),
            published is null ? null : new PublishedGuideLine(published.Explanation.Text,
                calls is null ? null : new GuideCallsLine(calls.Example.Name, calls.Code.Before, calls.Code.After) { FromTraffic = calls.Example.Values.FromTraffic, Origins = calls.Example.Values.Origins.Count == 0 ? null : [.. calls.Example.Values.Origins] })), MigrationGuideLineJson.Default.MigrationGuideLine);
    }

    /// <summary>The reviews of these lines that are of this API, in their order, a line that cannot be read skipped and reported to <paramref name="skipped"/>.</summary>
    internal static MigrationGuideReviews ReviewsOf(IEnumerable<string> lines, ApiName api, Action<string> skipped) =>
        MigrationGuideReviews.Of(lines.Select(line => Read(line, skipped)).OfType<MigrationGuideLine>().Where(line => line.Api == api.Value).Select(ReviewOf));

    private static MigrationGuideLine? Read(string line, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(line, MigrationGuideLineJson.Default.MigrationGuideLine) is { Api: not null, Guide: not null, Team: not null, At: not null } read
                && TeamSpaceId.IsTeamSpace(read.Team) ? read : Skipped(skipped);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            return Skipped(skipped);
        }
    }

    private static MigrationGuideLine? Skipped(Action<string> skipped)
    {
        skipped("a review of a migration guide that cannot be read");
        return null;
    }

    private static MigrationGuideReview ReviewOf(MigrationGuideLine line) => new(new MigrationGuideId(line.Guide), new GuideVerdict(
        new GuideReviewer(new TeamSpaceId(line.Team), StoreFiles.Instant(line.At)),
        line.Published is { } published
            ? new PublishedGuide(new GuideExplanation(published.Explanation ?? string.Empty),
                published.Calls is { Example: not null, Before: not null } calls ? new MigrationCalls(new GuideExample(calls.Example, new GuideValues(calls.FromTraffic, [.. calls.Origins ?? []])), new CallPair(calls.Before, calls.After)) : null)
            : null));
}

/// <summary>One review as a line. Additions only.</summary>
internal sealed record MigrationGuideLine(string Api, string Guide, string Team, string At, PublishedGuideLine? Published);

/// <summary>The guide published by an acceptance: its explanation and its calls.</summary>
internal sealed record PublishedGuideLine(string? Explanation, GuideCallsLine? Calls);

/// <summary>The calls of a guide published, and the verified example they are drawn from.</summary>
internal sealed record GuideCallsLine(string? Example, string? Before, string? After)
{
    /// <summary>Whether the traffic gave that example (FR-607); none in a line written before it was kept.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? FromTraffic { get; init; }

    /// <summary>
    /// The kinds of origin of the values of that example, never a value (NFR-02); none when Foundry could not establish them, and in a
    /// line written before they were kept.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Origins { get; init; }
}

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(MigrationGuideLine))]
internal sealed partial class MigrationGuideLineJson : JsonSerializerContext;
