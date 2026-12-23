using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// A decision on the recette address of an API as one JSON line (FR-502), the same in the file and in the database of the state:
/// its identifier, the API, the address replaced and the new one (none when there is none), the person, the owner team and the
/// instant. A line that cannot be read, or whose address is none a secret may be sent to, is skipped and reported.
/// </summary>
internal static class RecetteLines
{
    /// <summary>The line of this decision on the recette address of this API.</summary>
    internal static string LineOf(ApiName api, RecetteDecisionId id, RecetteDecision decision)
    {
        var ((from, to), (by, at)) = (decision.Change, decision.Trace);
        return JsonSerializer.Serialize(new RecetteLine(
            id.Text, api.Value, from?.Value, to?.Value, by.Person, by.Team.Value, StoreFiles.InstantText(at)), RecetteLineJson.Default.RecetteLine);
    }

    /// <summary>The identifier of the decision of a line; none when the line cannot be read.</summary>
    internal static string? IdOf(string line, Action<string> skipped) => Read(line, skipped)?.Id;

    /// <summary>The decisions of these lines that are of this API, in their order.</summary>
    internal static RecetteDecisions DecisionsOf(IEnumerable<string> lines, ApiName api, Action<string> skipped) =>
        RecetteDecisions.Of(DecisionsOf(lines, new HashSet<ApiName> { api }, skipped).Select(decided => decided.Decision));

    /// <summary>The decisions of these lines that are of these APIs, in their order, a line that cannot be read skipped and reported to <paramref name="skipped"/>.</summary>
    internal static IReadOnlyList<ApiRecetteDecision> DecisionsOf(IEnumerable<string> lines, IReadOnlySet<ApiName> apis, Action<string> skipped) =>
        [.. lines.Select(line => Read(line, skipped)).OfType<RecetteLine>()
            .Select(line => new ApiRecetteDecision(new ApiName(line.Api), DecisionOf(line)))
            .Where(decided => apis.Contains(decided.Api))];

    private static RecetteLine? Read(string line, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(line, RecetteLineJson.Default.RecetteLine) is { Id: not null, Api: not null, Person: not null, Team: not null, At: not null } read
                && TeamSpaceId.IsTeamSpace(read.Team) && IsAddress(read.From) && IsAddress(read.To) && StoreFiles.Instant(read.At) != default
                ? read
                : Skipped(skipped);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            return Skipped(skipped);
        }
    }

    private static bool IsAddress(string? written) => written is null || RecetteAddress.Served(written) is not null;

    private static RecetteLine? Skipped(Action<string> skipped)
    {
        skipped("a decision on the recette address of an API that cannot be read");
        return null;
    }

    private static RecetteDecision DecisionOf(RecetteLine line) => new(
        new RecetteChange(RecetteAddress.Served(line.From), RecetteAddress.Served(line.To)),
        new RecetteTrace(new RecetteDecider(line.Person, new TeamSpaceId(line.Team)), StoreFiles.Instant(line.At)));
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record RecetteLine(string Id, string Api, string? From, string? To, string Person, string Team, string At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(RecetteLine))]
internal sealed partial class RecetteLineJson : JsonSerializerContext;
