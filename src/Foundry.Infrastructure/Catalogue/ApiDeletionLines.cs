using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// A decision on the deletion of an API as one JSON line (A2.9), the same in the file and in the database of the state: its identifier, what
/// was done (<c>deleted</c>, <c>restored</c>), the API, the team spaces that owned it then, who decided it and when.
/// </summary>
internal static class ApiDeletionLines
{
    private const string Deleted = "deleted";
    private const string Restored = "restored";

    /// <summary>The line of this decision.</summary>
    internal static string LineOf(ApiDeletionDecisionId id, ApiDeletionDecision decision)
    {
        var ((step, (api, owner)), (person, at)) = decision;
        return JsonSerializer.Serialize(
            new ApiDeletionLine(id.Text, step == ApiDeletionStep.Deletion ? Deleted : Restored, api.Value, OwnerOf(owner), person, StoreFiles.InstantText(at)), ApiDeletionLineJson.Default.ApiDeletionLine);
    }

    /// <summary>
    /// The decisions the lines hold, in their order. A line that cannot be read, or of a step this version does not know, is never skipped:
    /// skipping a deletion would show the API again.
    /// </summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static ApiDeletions DecisionsOf(IEnumerable<string> lines) => ApiDeletions.Of(lines.Select(Read).Select(DecisionOf));

    /// <summary>Whether one of the lines is the decision of this identifier.</summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static bool Keep(IEnumerable<string> lines, ApiDeletionDecisionId id) => lines.Any(line => Read(line).Id == id.Text);

    private static ApiDeletionLine Read(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, ApiDeletionLineJson.Default.ApiDeletionLine) is { Id: not null, Api: not null, Owner: not null, Person: not null, At: not null } read
                ? read
                : throw Unreadable(null);
        }
        catch (JsonException error)
        {
            throw Unreadable(error);
        }
    }

    private static ApiDeletionDecision DecisionOf(ApiDeletionLine line)
    {
        try
        {
            return new ApiDeletionDecision(new ApiDeletionChange(StepOf(line.Step), new DecidedApi(new ApiName(line.Api!), OwnerOf(line.Owner!))), new ApiDeletionTrace(line.Person!, StoreFiles.Instant(line.At!)));
        }
        catch (FormatException error)
        {
            throw Unreadable(error);
        }
    }

    private static ApiDeletionOwnerLine OwnerOf(ApiOwner owner) => new([.. owner.Teams.Select(team => team.Value)], !owner.IsUnknown());

    private static ApiOwner OwnerOf(ApiDeletionOwnerLine owner) => (owner.Known, owner.Teams) switch
    {
        (true, { } teams) when teams.All(TeamSpaceId.IsTeamSpace) => ApiOwner.Of(teams.Select(team => new TeamSpaceId(team))),
        (false, { Count: 0 }) => ApiOwner.Unknown(),
        _ => throw Unreadable(null),
    };

    private static ApiDeletionStep StepOf(string? step) => step switch
    {
        Deleted => ApiDeletionStep.Deletion,
        Restored => ApiDeletionStep.Restoration,
        _ => throw Unreadable(null),
    };

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on the deletion of an API cannot be read", cause);
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record ApiDeletionLine(string? Id, string? Step, string? Api, ApiDeletionOwnerLine? Owner, string? Person, string? At);

/// <summary>Who owned the API: its team spaces, none without owner, and whether Foundry could tell.</summary>
internal sealed record ApiDeletionOwnerLine(IReadOnlyList<string>? Teams, bool? Known);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ApiDeletionLine))]
internal sealed partial class ApiDeletionLineJson : JsonSerializerContext;
