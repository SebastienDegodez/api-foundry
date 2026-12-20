using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// A decision on the visibility of an API as one JSON line (A5.2), the same in the file and in the database of the state: its
/// identifier, the API, the visibility replaced and the new one (<c>internal</c>, <c>public</c>, <c>private</c>), the person,
/// the owner team and the instant. A line that cannot be read is skipped and reported.
/// </summary>
internal static class VisibilityLines
{
    /// <summary>The line of this decision on the visibility of this API.</summary>
    internal static string LineOf(ApiName api, VisibilityDecisionId id, VisibilityDecision decision)
    {
        var ((from, to), (by, at)) = (decision.Change, decision.Trace);
        return JsonSerializer.Serialize(new VisibilityLine(
            id.Text, api.Value, TextOf(from), TextOf(to), by.Person, by.Team.Value, StoreFiles.InstantText(at)), VisibilityLineJson.Default.VisibilityLine);
    }

    /// <summary>The identifier of the decision of a line; none when the line cannot be read.</summary>
    internal static string? IdOf(string line, Action<string> skipped) => Read(line, skipped)?.Id;

    /// <summary>The decisions of these lines that are of this API, in their order, a line that cannot be read skipped and reported to <paramref name="skipped"/>.</summary>
    internal static VisibilityDecisions DecisionsOf(IEnumerable<string> lines, ApiName api, Action<string> skipped) =>
        VisibilityDecisions.Of(lines.Select(line => Read(line, skipped)).OfType<VisibilityLine>().Where(line => line.Api == api.Value).Select(DecisionOf));

    /// <summary>The APIs whose last decision among these lines made them private, a line that cannot be read skipped and reported.</summary>
    internal static PrivateApis PrivateOf(IEnumerable<string> lines, Action<string> skipped) =>
        PrivateApis.Of(lines.Select(line => Read(line, skipped)).OfType<VisibilityLine>()
            .GroupBy(line => line.Api)
            .Select(journal => KeyValuePair.Create(new ApiName(journal.Key), VisibilityDecisions.Of(journal.Select(DecisionOf)))));

    private static VisibilityLine? Read(string line, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(line, VisibilityLineJson.Default.VisibilityLine) is { Id: not null, Api: not null, From: not null, To: not null, Person: not null, Team: not null, At: not null } read
                && TeamSpaceId.IsTeamSpace(read.Team) && VisibilityOf(read.From) is not null && VisibilityOf(read.To) is not null
                ? read
                : Skipped(skipped);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            return Skipped(skipped);
        }
    }

    private static VisibilityLine? Skipped(Action<string> skipped)
    {
        skipped("a decision on the visibility of an API that cannot be read");
        return null;
    }

    private static VisibilityDecision DecisionOf(VisibilityLine line) => new(
        new VisibilityChange(VisibilityOf(line.From)!.Value, VisibilityOf(line.To)!.Value),
        new VisibilityTrace(new VisibilityDecider(line.Person, new TeamSpaceId(line.Team)), StoreFiles.Instant(line.At)));

    private static string TextOf(ApiVisibility visibility) => visibility switch
    {
        ApiVisibility.Public => "public",
        ApiVisibility.Private => "private",
        _ => "internal",
    };

    private static ApiVisibility? VisibilityOf(string text) => text switch
    {
        "public" => ApiVisibility.Public,
        "private" => ApiVisibility.Private,
        "internal" => ApiVisibility.Internal,
        _ => null,
    };
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record VisibilityLine(string Id, string Api, string From, string To, string Person, string Team, string At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(VisibilityLine))]
internal sealed partial class VisibilityLineJson : JsonSerializerContext;
